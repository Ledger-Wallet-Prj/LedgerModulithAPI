namespace Wallet.Wallet.Constants;

internal class WalletRouteConsts
{
    internal const string BaseWalletRoute = "api/wallet";
    
    internal const string GetWalletById = $"{BaseWalletRoute}/{{id}}";
    
    internal const string GetAllWalletsForOwner =  $"{BaseWalletRoute}/owner/{{id}}";
}