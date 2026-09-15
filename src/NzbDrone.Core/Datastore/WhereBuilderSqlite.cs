using System.Collections.Generic;
using System.Linq.Expressions;

namespace NzbDrone.Core.Datastore
{
    public class WhereBuilderSqlite : WhereBuilder
    {
        public WhereBuilderSqlite(Expression filter, bool requireConcreteValue, int seq)
            : base(requireConcreteValue, seq)
        {
            Build(filter);
        }

        // SQLite LIKE already ignores ASCII case, and IN takes a plain list.
        protected override string LikeOperator => "LIKE";

        protected override string EnumerableContainsPrefix => " IN ";

        protected override string EnumerableContainsSuffix => ")";

        protected override void AppendInlineIntegerList(IEnumerable<int> items)
        {
            Append("(");
            Append(string.Join(", ", items));
            Append(")");
        }
    }
}
