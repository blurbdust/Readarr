using System;
using System.Linq.Expressions;
using Dapper;

namespace NzbDrone.Core.Datastore
{
    public abstract class WhereBuilder : ExpressionVisitor
    {
        public DynamicParameters Parameters { get; protected set; }

        // Since .NET 10 / C# 14, `array.Contains(item)` binds to the span-based
        // MemoryExtensions.Contains overload rather than Enumerable.Contains, which means
        // the source array arrives wrapped in a ReadOnlySpan<T>.op_Implicit conversion.
        // Unwrap it so the underlying array expression can be evaluated and visited as before.
        protected static Expression UnwrapSpanConversion(Expression expression)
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
    }
}
