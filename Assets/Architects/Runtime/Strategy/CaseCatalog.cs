using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// Single cases written out by hand (M009). Each belongs to one place and one entity, opens like any other report and is met once in a campaign; what the neighbours say, and what
    /// else there is to do there, is its own. The rules and the ways to solve it are the common ones.
    /// </summary>
    public static class CaseCatalog
    {
        /// <summary>Statements replace the first lines of the report. Aim: something else wanted there, or Neutralize for nothing. News: what the file says about it.</summary>
        public sealed record Written(string Id, string Name, string Site, EntityKind Kind, string Source, string[] Statements, Aim Aim = Aim.Neutralize, string News = null, Brief Brief = null)
        {
            public void Tell(Case c) { for (int i = 0; i < Statements.Length; i++) if (i < c.Report.Count) c.Report[i] = Statements[i]; else c.Report.Add(Statements[i]); }
        }
        public static readonly Written[] All =
        {
            // somebody here is not who they say
            new("secondwaking", "The Second Waking", "Hospital", EntityKind.Shapeshifter, "A ward sister, by letter", new[] { "A man was discharged from the east wing in good health on Friday. On Sunday we found him in bed, in bandages, and he has been there all along.", "He was signed out by somebody who writes with the other hand.", "The bandages were folded very neatly under the mattress. They were not all bandages." }),
            new("bestman", "The Best Man", "Farmhouse", EntityKind.Shapeshifter, "The bride's mother", new[] { "In every one of the wedding pictures he is looking at the groom, and in every one of them he looks a little more like him.", "The dog will not take food from the husband any more. It takes it from the photograph.", "He told the story of how they met. It was word for word how I had told it to him." }, Aim.Protect, "The sister saw two of them in the yard. She has shut herself in and will only talk through the door."),
            // something is heard
            new("glassorgan", "Music for Glasses", "Mill", EntityKind.Banshee, "The county school orchestra", new[] { "Forty tumblers were set out on the grain floor for the children to play. They went on after the children had gone home.", "All of it on one note, and I teach music, and I could not tell you which.", "The boy who poured the water is in bed, and there is nothing wrong with him that the doctor can find." }, Aim.Recover, "The school wants its tape of the rehearsal back, and so do we.", new Brief { Relic = "Rehearsal tape", RelicText = "Forty tumblers and thirty children. After the children stop, there are forty-one." }),
            new("bellfounder", "The Bell That Was Not Rung", "Chapel", EntityKind.Banshee, "The bell ringers of St. Brendan's", new[] { "The bell is heard from the road on nights when the rope is tied up. It is not the bell. The bell is in B.", "The verger lost the hearing in one ear, and says he would not have missed it.", "There has been a funeral on the Thursday, four Thursdays running." }),
            // the light goes
            new("sixtybulbs", "Sixty Bulbs", "Farmhouse", EntityKind.Shadow, "Dunmore hardware store", new[] { "Sixty light bulbs since August, all on credit, and the house is as dark as a boot.", "I drove past at nine. There was one window lit. Then somebody crossed it, and it was not lit.", "She asked me for the kind that does not cast a shadow. I said there was no such kind. She said, then I will take ten of the other." }),
            new("lastlamp", "The Last Lamp on the Level", "Quarry", EntityKind.Shadow, "A retired lampman", new[] { "I hung forty lamps in the drift for thirty years and I know what a draught does to a flame. It was not a draught.", "They go from the far end. One, and one, and one, about as fast as a man walks.", "There was a surveyor went in with a good battery lamp on Tuesday. The lamp was on when we found it. You could not see that it was." }, Aim.Rescue, "The surveyor has not come out again.", new Brief { Guest = "Martin Oake", GuestRole = "a surveyor for the county" }),
        };
        public static Written Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(w => w.Id == id);
    }
}
