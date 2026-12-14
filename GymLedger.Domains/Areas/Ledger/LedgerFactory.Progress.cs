using GymLedger.Domains.Areas.Ledger.QueryHandlers;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;

namespace GymLedger.Domains.Areas.Ledger
{
    public static partial class LedgerFactory
    {
        public static IQueryHandler<GetProgressHintQuery, ProgressHintView> GetProgressHintQueryHandler(GetProgressHintQuery query)
        {
            return new GetProgressHintQueryValidator(new GetProgressHintQueryHandler(query), query);
        }
    }
}
