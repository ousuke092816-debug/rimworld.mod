using Inheritance.Core;
using K = Inheritance.Core.HubKey;

namespace Inheritance.World
{
    internal sealed partial class HubPresenter
    {
        partial void DiplomaticExchange(HubFrame f, string nation, ref bool connected)
        {
            if (RimWorld17ExchangeWorld11.Current == null || RimWorld17ExchangeWorld11.Campaign == null) return;
            connected = true;
            f.Button(K.Send, delegate { RimWorld17ExchangeWorld11.Menu(nation); });
        }
    }
}
