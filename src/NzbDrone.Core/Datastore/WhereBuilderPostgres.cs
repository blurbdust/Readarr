using System.Collections.Generic;
using System.Linq.Expressions;

namespace NzbDrone.Core.Datastore
{
    public class WhereBuilderPostgres : WhereBuilder
    {
        public WhereBuilderPostgres(Expression filter, bool requireConcreteValue, int seq)
            : base(requireConcreteValue, seq)
        {
            Build(filter);
        }

        // Postgres LIKE is case-sensitive, and its set membership takes an array literal.
        protected override string LikeOperator => "ILIKE";

        protected override string EnumerableContainsPrefix => " = ANY (";

        protected override string EnumerableContainsSuffix => "))";

        protected override void AppendInlineIntegerList(IEnumerable<int> items)
        {
            Append("('{");
            Append(string.Join(", ", items));
            Append("}')");
        }
    }
}
