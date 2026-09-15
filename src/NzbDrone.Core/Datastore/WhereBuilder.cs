using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using Dapper;

namespace NzbDrone.Core.Datastore
{
    /// <summary>
    /// Translates a LINQ predicate into a SQL WHERE clause.
    /// </summary>
    /// <remarks>
    /// SQLite and Postgres differ in only a handful of places, so everything else lives
    /// here and the dialects supply just their differences through the members below.
    /// This used to be two 399-line files that were identical apart from seven lines,
    /// which meant fixing anything in here meant fixing it twice.
    /// </remarks>
    public abstract class WhereBuilder : ExpressionVisitor
    {
        private const DbType EnumerableMultiParameter = (DbType)(-1);

        private readonly StringBuilder _sb = new StringBuilder();
        private readonly string _paramNamePrefix;
        private readonly bool _requireConcreteValue;
        private int _paramCount;
        private bool _gotConcreteValue;

        protected WhereBuilder(bool requireConcreteValue, int seq)
        {
            _paramNamePrefix = string.Format("Clause{0}", seq + 1);
            _requireConcreteValue = requireConcreteValue;

            Parameters = new DynamicParameters();
        }

        public DynamicParameters Parameters { get; protected set; }

        /// <summary>
        /// The case-insensitive match operator. SQLite's LIKE already ignores ASCII case;
        /// Postgres needs ILIKE.
        /// </summary>
        protected abstract string LikeOperator { get; }

        /// <summary>
        /// Written immediately after the value being tested, opening a set-membership test:
        /// <c> IN </c> for SQLite, <c> = ANY (</c> for Postgres.
        /// </summary>
        protected abstract string EnumerableContainsPrefix { get; }

        /// <summary>
        /// Closes whatever <see cref="EnumerableContainsPrefix"/> opened, giving
        /// <c>(x IN @P1)</c> for SQLite and <c>(x = ANY (@P1))</c> for Postgres.
        /// </summary>
        protected abstract string EnumerableContainsSuffix { get; }

        /// <summary>
        /// Writes an integer list as a literal. These are inlined rather than parameterised
        /// so that a long list does not run into the provider's parameter limit.
        /// </summary>
        protected abstract void AppendInlineIntegerList(IEnumerable<int> items);

        /// <summary>
        /// Called by derived constructors once their dialect members are usable, rather than
        /// visiting from this constructor, which would dispatch to a half-built subclass.
        /// </summary>
        protected void Build(Expression filter)
        {
            if (filter != null)
            {
                Visit(filter);
            }
        }

        /// <summary>
        /// Appends to the clause being built. Only dialect overrides need this.
        /// </summary>
        protected void Append(string value) => _sb.Append(value);

        private string AddParameter(object value, DbType? dbType = null)
        {
            _gotConcreteValue = true;
            _paramCount++;
            var name = _paramNamePrefix + "_P" + _paramCount;
            Parameters.Add(name, value, dbType);
            return '@' + name;
        }

        protected override Expression VisitBinary(BinaryExpression expression)
        {
            _sb.Append('(');

            Visit(expression.Left);

            _sb.AppendFormat(" {0} ", Decode(expression));

            Visit(expression.Right);

            _sb.Append(')');

            return expression;
        }

        protected override Expression VisitMethodCall(MethodCallExpression expression)
        {
            var method = expression.Method.Name;

            switch (expression.Method.Name)
            {
                case "Contains":
                    ParseContainsExpression(expression);
                    break;

                case "StartsWith":
                    ParseStartsWith(expression);
                    break;

                case "EndsWith":
                    ParseEndsWith(expression);
                    break;

                default:
                    var msg = string.Format("'{0}' expressions are not yet implemented in the where clause expression tree parser.", method);
                    throw new NotImplementedException(msg);
            }

            return expression;
        }

        protected override Expression VisitMemberAccess(MemberExpression expression)
        {
            var tableName = expression?.Expression?.Type != null ? TableMapping.Mapper.TableNameMapping(expression.Expression.Type) : null;
            var gotValue = TryGetRightValue(expression, out var value);

            // Only use the SQL condition if the expression didn't resolve to an actual value
            if (tableName != null && !gotValue)
            {
                _sb.Append($"\"{tableName}\".\"{expression.Member.Name}\"");
            }
            else
            {
                if (value != null)
                {
                    // string is IEnumerable<Char> but we don't want to pick up that case
                    var type = value.GetType();
                    var typeInfo = type.GetTypeInfo();
                    var isEnumerable =
                        type != typeof(string) && (
                            typeInfo.ImplementedInterfaces.Any(ti => ti.IsGenericType && ti.GetGenericTypeDefinition() == typeof(IEnumerable<>)) ||
                            (typeInfo.IsGenericType && typeInfo.GetGenericTypeDefinition() == typeof(IEnumerable<>)));

                    var paramName = isEnumerable ? AddParameter(value, EnumerableMultiParameter) : AddParameter(value);
                    _sb.Append(paramName);
                }
                else
                {
                    _gotConcreteValue = true;
                    _sb.Append("NULL");
                }
            }

            return expression;
        }

        protected override Expression VisitConstant(ConstantExpression expression)
        {
            if (expression.Value != null)
            {
                var paramName = AddParameter(expression.Value);
                _sb.Append(paramName);
            }
            else
            {
                _gotConcreteValue = true;
                _sb.Append("NULL");
            }

            return expression;
        }

        private bool TryGetConstantValue(Expression expression, out object result)
        {
            result = null;

            if (expression is ConstantExpression constExp)
            {
                result = constExp.Value;
                return true;
            }

            return false;
        }

        private bool TryGetPropertyValue(MemberExpression expression, out object result)
        {
            result = null;

            if (expression.Expression is MemberExpression nested)
            {
                // Value is passed in as a property on a parent entity
                var container = (nested.Expression as ConstantExpression)?.Value;

                if (container == null)
                {
                    return false;
                }

                var entity = GetFieldValue(container, nested.Member);
                result = GetFieldValue(entity, expression.Member);
                return true;
            }

            return false;
        }

        private bool TryGetVariableValue(MemberExpression expression, out object result)
        {
            result = null;

            // Value is passed in as a variable
            if (expression.Expression is ConstantExpression nested)
            {
                result = GetFieldValue(nested.Value, expression.Member);
                return true;
            }

            return false;
        }

        private bool TryGetRightValue(Expression expression, out object value)
        {
            value = null;

            if (TryGetConstantValue(expression, out value))
            {
                return true;
            }

            var memberExp = expression as MemberExpression;

            if (TryGetPropertyValue(memberExp, out value))
            {
                return true;
            }

            if (TryGetVariableValue(memberExp, out value))
            {
                return true;
            }

            return false;
        }

        private object GetFieldValue(object entity, MemberInfo member)
        {
            if (member.MemberType == MemberTypes.Field)
            {
                return (member as FieldInfo).GetValue(entity);
            }

            if (member.MemberType == MemberTypes.Property)
            {
                return (member as PropertyInfo).GetValue(entity);
            }

            throw new ArgumentException(string.Format("WhereBuilder could not get the value for {0}.{1}.", entity.GetType().Name, member.Name));
        }

        private bool IsNullVariable(Expression expression)
        {
            if (expression.NodeType == ExpressionType.Constant &&
                TryGetConstantValue(expression, out var constResult) &&
                constResult == null)
            {
                return true;
            }

            if (expression.NodeType == ExpressionType.MemberAccess &&
                expression is MemberExpression member &&
                ((TryGetPropertyValue(member, out var result) && result == null) ||
                 (TryGetVariableValue(member, out result) && result == null)))
            {
                return true;
            }

            return false;
        }

        private string Decode(BinaryExpression expression)
        {
            if (IsNullVariable(expression.Right))
            {
                switch (expression.NodeType)
                {
                    case ExpressionType.Equal: return "IS";
                    case ExpressionType.NotEqual: return "IS NOT";
                }
            }

            switch (expression.NodeType)
            {
                case ExpressionType.AndAlso: return "AND";
                case ExpressionType.And: return "AND";
                case ExpressionType.Equal: return "=";
                case ExpressionType.GreaterThan: return ">";
                case ExpressionType.GreaterThanOrEqual: return ">=";
                case ExpressionType.LessThan: return "<";
                case ExpressionType.LessThanOrEqual: return "<=";
                case ExpressionType.NotEqual: return "<>";
                case ExpressionType.OrElse: return "OR";
                case ExpressionType.Or: return "OR";
                default: throw new NotSupportedException(string.Format("{0} statement is not supported", expression.NodeType.ToString()));
            }
        }

        private void ParseContainsExpression(MethodCallExpression expression)
        {
            var list = expression.Object;

            if (list != null && (list.Type == typeof(string)))
            {
                ParseStringContains(expression);
                return;
            }

            ParseEnumerableContains(expression);
        }

        /// <summary>
        /// Unwraps the implicit array-to-span conversion the compiler inserts for
        /// <c>array.Contains(item)</c>. Since .NET 10 / C# 14 that binds to
        /// <see cref="MemoryExtensions"/> rather than <see cref="Enumerable"/>, and the
        /// source array arrives wrapped in a ReadOnlySpan&lt;T&gt;.op_Implicit call.
        /// </summary>
        private static Expression UnwrapSpanConversion(Expression expression)
        {
            if (expression is MethodCallExpression call &&
                call.Method.Name == "op_Implicit" &&
                call.Arguments.Count == 1 &&
                call.Method.DeclaringType != null &&
                call.Method.DeclaringType.IsGenericType)
            {
                var definition = call.Method.DeclaringType.GetGenericTypeDefinition();

                if (definition == typeof(ReadOnlySpan<>) || definition == typeof(Span<>))
                {
                    return call.Arguments[0];
                }
            }

            return expression;
        }

        private void ParseEnumerableContains(MethodCallExpression body)
        {
            // Fish out the list and the item to compare
            // It's in a different form for arrays and Lists
            var list = body.Object;
            Expression item;

            if (list != null)
            {
                // Generic collection
                item = body.Arguments[0];
            }
            else
            {
                // Static method. Either Enumerable.Contains(source, item), or - since
                // .NET 10 / C# 14 resolves `array.Contains(item)` to the span overload -
                // MemoryExtensions.Contains(ReadOnlySpan<T>, item) with an optional comparer.
                var declaringType = body.Method.DeclaringType;

                if ((declaringType != typeof(Enumerable) && declaringType != typeof(MemoryExtensions)) ||
                    body.Arguments.Count < 2 ||
                    body.Arguments.Count > 3)
                {
                    throw new NotSupportedException("Unexpected form of Enumerable.Contains");
                }

                // A custom equality comparer has no SQL equivalent; the compiler passes null here.
                if (body.Arguments.Count == 3 &&
                    !(body.Arguments[2] is ConstantExpression comparer && comparer.Value == null))
                {
                    throw new NotSupportedException("Contains with a custom IEqualityComparer is not supported");
                }

                list = UnwrapSpanConversion(body.Arguments[0]);
                item = body.Arguments[1];
            }

            _sb.Append('(');

            Visit(item);

            _sb.Append(EnumerableContainsPrefix);

            // hardcode the integer list if it exists to bypass parameter limit
            if (item.Type == typeof(int) && TryGetRightValue(list, out var value))
            {
                AppendInlineIntegerList((IEnumerable<int>)value);

                _gotConcreteValue = true;
            }
            else
            {
                Visit(list);
            }

            _sb.Append(EnumerableContainsSuffix);
        }

        private void ParseStringContains(MethodCallExpression body)
        {
            _sb.Append('(');

            Visit(body.Object);

            _sb.Append($" {LikeOperator} '%' || ");

            Visit(body.Arguments[0]);

            _sb.Append(" || '%')");
        }

        private void ParseStartsWith(MethodCallExpression body)
        {
            _sb.Append('(');

            Visit(body.Object);

            _sb.Append($" {LikeOperator} ");

            Visit(body.Arguments[0]);

            _sb.Append(" || '%')");
        }

        private void ParseEndsWith(MethodCallExpression body)
        {
            _sb.Append('(');

            Visit(body.Object);

            _sb.Append($" {LikeOperator} '%' || ");

            Visit(body.Arguments[0]);

            _sb.Append(')');
        }

        public override string ToString()
        {
            var sql = _sb.ToString();

            if (_requireConcreteValue && !_gotConcreteValue)
            {
                var e = new InvalidOperationException("WhereBuilder requires a concrete condition");
                e.Data.Add("sql", sql);
                throw e;
            }

            return sql;
        }
    }
}
