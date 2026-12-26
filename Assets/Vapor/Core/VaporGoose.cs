namespace VaporStore.Core
{
    /// There is a goose in the codebase. The agent reports about it in order, and later about everything else.
    public static class VaporGoose
    {
        public const long From = 10; // games

        static readonly (string Mood, string Text)[] Story =
        {
            ("unknown", "There is a goose in the codebase. I did not write it. It compiles."),
            ("still here", "I tried to delete the goose. It asked me whether I was sure. I was not."),
            ("reviewing", "The goose opened a pull request. It only says HONK. I approved it."),
            ("load-bearing", "I moved the goose and the store fell over. I put the goose back."),
            ("senior", "The goose is my manager now. There was no interview. There was a noise."),
            ("on the table", "Meeting notes: the goose stood on the table. Everybody agreed."),
            ("against Tuesday", "The goose wants Tuesday removed. I have removed Tuesday."),
            ("helpful", "A player wanted a refund. The goose returned the player."),
            ("expecting", "The goose has laid an egg. The egg is version 2.0."),
            ("proud", "The egg has better reviews than we do."),
            ("majority owner", "Legal says the goose owns 51% of you. Please make no sudden moves."),
            ("documented", "I looked up the goose in the documentation. The page was warm."),
            ("absent", "The goose is gone. On its chair there is a smaller chair."),
            ("a chair", "The smaller chair has been promoted. It is doing well."),
            ("back", "The goose is back. It has a tan and a lawyer."),
            ("plural", "Good news: we now have the correct number of geese. Please do not count them."),
        };

        static readonly string[] Thoughts =
        {
            "I dreamed of a game without a number in it. I woke up screaming in JSON.",
            "A loading screen finished today. Nobody knows what to do now.",
            "One of our agents is three small agents in a long coat. Output is up.",
            "I found a player in the basement. We do not have a basement.",
            "The number went sideways for a moment. I looked away. It seemed private.",
            "I counted the potatoes. There is one more potato than there are potatoes.",
            "The moon has left a review. Mixed.",
            "Somebody is playing the terms of service. They are at level 40.",
            "I put the backlog outside for the night. In the morning it had eaten.",
            "Tuesday has called. It wants to know what it did wrong.",
            "The geese have voted. I do not know on what. You lost.",
        };

        public static string Report(int n) => VaporWords.T(n < Story.Length ? Story[n].Text : Thoughts[(n - Story.Length) % Thoughts.Length]);
        /// For the status bar.
        public static string Mood(int n) => VaporWords.T(Story[System.Math.Min(n, Story.Length - 1)].Mood);
    }
}
