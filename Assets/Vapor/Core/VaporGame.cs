using System;
using static VaporStore.Core.VaporWords;

namespace VaporStore.Core
{
    /// Any of the four billion games. Nothing is stored: everything follows from the ID.
    public readonly struct VaporGame
    {
        public readonly uint Id;
        public readonly string Title, Tags, Review;
        public readonly string Hours;
        public readonly bool NeverPlayed;

        // VaporMap.shader picks the same words to draw the cover and its label; the first 20 words of Second and Third are cells 0-19 and 20-39 of Art/VaporIcons.png, the others 48-91 and 92-135
        static readonly string[] First = { "Idle", "Cozy", "Dark", "Super", "Tiny", "Infinite", "Lonely", "Ultimate", "Medieval", "Haunted", "Realistic", "Quantum", "Epic", "Sad", "Untitled", "Procedural", "Forbidden", "Relaxing", "Extreme", "Honest" };
        static readonly string[] Second = { "Tax", "Goose", "Lawn", "Dungeon", "Elevator", "Potato", "Wizard", "Parking", "Zombie", "Cube", "Office", "Clicker", "Farm", "Queue", "Submarine", "Bread", "Sock", "Dragon", "Printer", "Cat",
            "Toaster", "Pigeon", "Cactus", "Ghost", "Frog", "Pizza", "Banana", "Mushroom", "Penguin", "Octopus", "Snail", "Pirate", "Vampire", "Astronaut", "Ninja", "Viking", "Alien", "Unicorn", "Shark", "Bee", "Hamster", "Raccoon", "Capybara", "Crab", "Toilet", "Laundry", "Fridge", "Vending", "Lamp", "Teapot", "Coffee", "Donut", "Burger", "Egg", "Cheese", "Noodle", "Pickle", "Rocket", "Train", "Tractor", "Taxi", "Volcano", "Castle", "Gnome" };
        static readonly string[] Third = { "Simulator", "Tycoon", "Survivors", "Clicker", "Souls", "Manager", "Royale", "Story", "Defence", "Factory", "Quest", "Together", "Roguelike", "Shift", "Legends", "Dating", "Prologue", "Online", "Demake", "Evolved",
            "Builder", "Racing", "Puzzle", "Detective", "Golf", "Chess", "Poker", "Karaoke", "Disco", "Kitchen", "Fishing", "Mining", "Heist", "Hacker", "Escape", "Pharmacy", "Rescue", "Delivery", "Rush", "Boxing", "Bowling", "Archery", "Airlines", "Harbour", "Nights", "Magic", "Alchemy", "Loot", "Therapy", "Wedding", "Birthday", "Christmas", "Halloween", "Demolition", "Invasion", "Painter", "Paparazzi", "Radio", "Academy", "Casino", "Orchestra", "Magnet", "Weather", "Rewards" };
        static readonly string[] Ends = { "", "", "", "", " 2", " 3", " 2: Origins", ": Remastered", " (Demo)", ": Game of the Year Edition", " VR", " 4K", ": The Final Chapter", " 2.0", ": Definitive Edition", " II" };
        static readonly string[] TagWords = { "Idle", "Early Access", "Made by agents", "Made for agents", "No gameplay", "Singleplayer", "Zero players", "Story rich", "Open world", "Loading screen", "Cute", "Difficult menu", "Walking", "Walking slowly", "Pixels", "One pixel" };
        static readonly string[] Reviews =
        {
            "Mostly Negative", "Mixed", "Mostly Positive", "Overwhelmingly Fine", "\"I left it running.\"", "\"Better than the last one, which was this one.\"",
            "\"My agent loved it.\"", "\"As an agent, I cried.\"", "\"10 / 10, did not start.\"", "\"Refunded, bought again by mistake.\"", "\"It is a game.\"", "No reviews. No players.",
            "\"My lamp plays it now.\"", "\"It knew my name. I am a spoon.\"", "\"Smells like Wednesday.\"", "\"The goose told me to write this.\"", "\"I married the pause button.\"",
            "\"Too short. I am 4 metres tall now.\"", "\"Finished it. It finished me back.\"", "Reviewed by a horse: \"no\"",
        };

        public VaporGame(uint id)
        {
            Id = id; uint h = Mix(id);
            int Pick(int n) { h = Mix(h + 0x9E3779B9); return (int)(h % (uint)n); }
            // All 16 variations of a design are the same game with another first word
            var d = new VaporDesign(id);
            string a = First[(Mix(d.Number) % 20 + d.Variation) % 20], b = Second[d.Noun], c = Third[d.Genre];
            Title = a + " " + b + " " + c + Ends[Pick(Ends.Length)];
            int t = Pick(TagWords.Length);
            Tags = T(TagWords[t]) + ", " + T(TagWords[(t + 1 + Pick(TagWords.Length - 1)) % TagWords.Length]);
            Review = T(Reviews[Pick(Reviews.Length)]);
            int minutes = Pick(4) == 0 ? Pick(40) : 0;
            NeverPlayed = minutes == 0 || id == uint.MaxValue; Hours = NeverPlayed ? T("never played") : F("played for {0} hours", (minutes / 60f).ToString("0.0", Numbers));
            if (id == 0) { Title = "Vapor"; Tags = T("Store"); Review = T("ID 0 belongs to the store itself."); Hours = T("always running"); NeverPlayed = false; }
            if (id == 1) { Title = "Clicker Clicker"; Tags = T("Your first game"); Review = T("\"So proud of you.\" (your mother)"); Hours = F("played for {0} hours", .1.ToString("0.0", Numbers)); NeverPlayed = false; }
            if (id == uint.MaxValue) { Title = "The Last Game"; Tags = T("No sequel possible"); Review = T("\"Now what?\""); }
        }

        public static string Noun(int i) => Second[i];
        public static string Genre(int i) => Third[i];

        internal static uint Mix(uint x)
        {
            unchecked { x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16; return x; }
        }
    }

    /// Where every game stands: 65,536 x 65,536 places are exactly all 32-bit IDs. The first n games always form a square.
    public static class VaporPlace
    {
        public const int Side = 65536;

        public static uint IdAt(int x, int y)
        {
            uint k = (uint)Math.Max(x, y);
            return x == (int)k ? k * k + (uint)y : k * k + k + (k - (uint)x);
        }

        public static (int X, int Y) Of(uint id)
        {
            uint k = (uint)Math.Sqrt(id);
            while ((ulong)k * k > id) k--;
            while ((ulong)(k + 1) * (k + 1) <= id) k++;
            uint rest = id - k * k;
            return rest <= k ? ((int)k, (int)rest) : ((int)(2 * k - rest), (int)k);
        }
    }

    public static class VaporNews
    {
        static readonly (long At, string Text)[] All =
        {
            (1, "Your first game is live. Your mother added it to her wishlist."),
            (10, "10 games. Somebody finished one by accident."),
            (50, "50 games. A stranger has returned one that you have not made yet."),
            (100, "100 games. Critics ask whether you are all right."),
            (500, "500 games. They were counted by a man called Kevin. Nobody hired Kevin."),
            (1000, "1,000 games. The category \"New\" now refreshes while you read it."),
            (5000, "5,000 games. One of them is a sandwich. Quality control ate the evidence."),
            (10000, "10,000 games. A player tried all of them and has become a farmer."),
            (50000, "50,000 games. The store is now visible from space. Space has asked you to stop."),
            (100000, "100,000 games. That was every game ever sold. You did it since breakfast."),
            (500000, "500,000 games. Two of them have moved in together. They want a smaller window."),
            (1000000, "1,000,000 games. The search box was removed out of kindness."),
            (5000000, "5,000,000 games. The sea has gone out to make room. It left a note."),
            (10000000, "10,000,000 games. The last human player asks if there is a book version."),
            (50000000, "50,000,000 games. Kevin has finished counting. He got 12."),
            (100000000, "100,000,000 games. Agents started a union, then a game about the union."),
            (500000000, "500,000,000 games. A court has ruled that you are a kind of weather."),
            (1000000000, "1,000,000,000 games. An agent recommended a game to another agent. Both were the game."),
            (2147483648, "2,147,483,648 games. Older software now believes you have minus two billion."),
            (4000000000, "4,000,000,000 games. The end of the numbers can be seen from here."),
        };

        /// The newest message that was reached between two counts, or null.
        public static string Between(long before, long now)
        {
            for (int i = All.Length - 1; i >= 0; i--) if (before < All[i].At && now >= All[i].At) return T(All[i].Text);
            return null;
        }
    }
}
