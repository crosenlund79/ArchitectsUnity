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
            // the motel on the coast road
            new("numberfive", "The Guest in Number Five", "Motel", EntityKind.Shapeshifter, "A travelling salesman", new[] { "I sat across from the manager at breakfast. When I went to pay, the manager was behind the counter, and had not had breakfast.", "The register has the same signature on eleven lines. It gets better as it goes down the page.", "Somebody knocked and asked to borrow my razor. It was my voice." }, Aim.Rescue, "The guest in number five paid for a week. The key is not on its hook, and nobody has seen the person it was given to since Monday.", new Brief { Guest = "Walter Pruitt", GuestRole = "a salesman, on the road" }),
            new("vacancy", "Vacancy", "Motel", EntityKind.Shadow, "A lorry driver on the night run", new[] { "The sign goes out one letter at a time, from the left, and then it goes on again from the left. Nobody is at the switch.", "I took a room and slept with the lamp on. In the morning it was on, and warm, and the room was dark until I opened the curtain.", "The electrician has been four times. He will not come after three in the afternoon now." }),
            new("latearrival", "Late Arrival", "Motel", EntityKind.Vampire, "The chambermaid", new[] { "There is a guest who has paid until the spring and never had the bed changed. It has never been slept in.", "He asked me very politely whether he might come in. It is his own room.", "Two of the regulars have gone home to their wives, looking like they had been in hospital." }),
            // Aldermoor House
            new("bellboard", "The Bell for the Nursery", "Estate", EntityKind.Banshee, "The caretaker at Aldermoor", new[] { "There are nine bells on the board in the passage, and one of them rings at night. It is the nursery. There has not been a nursery since 1911.", "I cut the wire. It is not the bell that one hears, it is what the bell is answering.", "The window glass on the garden side has gone all to stars, and not a pane has fallen." }, Aim.Protect, "The caretaker will not leave the house. \"Somebody has to be here when she stops.\"", new Brief { Guest = "Agnes Thorne", GuestRole = "caretaker at Aldermoor House", GuestFemale = true }),
            new("ninthpupil", "The Ninth Pupil", "Estate", EntityKind.Ghost, "A former schoolmaster", new[] { "I had eight in the top class. I marked nine exercise books every Friday for a year, and I never once thought about it.", "She was always in the back row in the photographs. I have the photographs here. The back row is empty.", "They closed the school for the drains. There was nothing wrong with the drains." }, Aim.Recover, "The class register was never handed in to the county. It is still in the house.", new Brief { Relic = "Class register, 1954", RelicText = "Eight names in ink. Between the fifth and the sixth there is a line where the pen has gone over nothing, every day for a year." }),
            new("wrongend", "The Wrong End of the House", "Estate", EntityKind.Shadow, "An auctioneer's clerk", new[] { "We made the inventory from the front to the back and the lamps went out behind us, room by room, as if somebody were seeing to it.", "There is a stain on the gallery wall the shape of a person with an arm up. It has moved two pictures along since Tuesday.", "The house has its own generator. It runs perfectly well. It is what it is running that I do not understand." }),
        };
        public static Written Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(w => w.Id == id);
    }
}
