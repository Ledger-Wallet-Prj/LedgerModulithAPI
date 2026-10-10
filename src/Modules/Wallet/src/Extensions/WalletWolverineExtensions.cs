// using Wallet.Data;
// using Wolverine;
// using Wolverine.Persistence.Durability;
// using Wolverine.Postgresql;
//
// namespace Wallet.Extensions;
//
// public static class WalletWolverineExtensions
// {
//     public static WolverineOptions AddWalletWolverineStore(this WolverineOptions options, string connectionString)
//     {
//         options
//             .PersistMessagesWithPostgresql(connectionString, role: MessageStoreRole.Ancillary)
//             .Enroll<WalletContext>();
//
//         return options;
//     }
// }