using UnityEngine;

namespace DarkRealms
{
    public enum QuestStage { MeetKael, ClearWatchstone, ExploreCrypt, ReturnSeal, ConfrontQueen, ReadTestimony, Finale }
    public enum SoulDecision { None, Release, Preserve }

    [CreateAssetMenu(menuName = "Dark Realms/Ravenwatch Quest")]
    public sealed class RavenwatchQuest : ScriptableObject
    {
        [field: SerializeField] public string Title { get; private set; } = "A Light Below Ravenwatch";
        [field: SerializeField, TextArea] public string Opening { get; private set; } =
            "The dead have taken our road. Clear the Watchstone and follow its light into the crypt. Bring back Ravenwatch's seal.";
        [field: SerializeField, TextArea] public string Report { get; private set; } =
            "The Castellan kept this seal to hide the royal passage. It opens the catacombs from here. Find Queen Elara, and learn what the Order left beneath her throne.";
        [field: SerializeField, Min(0)] public int RewardExperience { get; private set; } = 80;

        public string Objective(QuestStage stage) => stage switch
        {
            QuestStage.MeetKael => "Speak to Kael Draven in camp.",
            QuestStage.ClearWatchstone => "Find the Watchstone and defeat its guardians.",
            QuestStage.ExploreCrypt => "Enter the crypt and recover the Ravenwatch Seal.",
            QuestStage.ReturnSeal => "Bring the seal back to Kael Draven.",
            QuestStage.ConfrontQueen => "Enter the Royal Catacombs and confront Queen Elara.",
            QuestStage.ReadTestimony => "Read Elara's testimony at the foot of the throne.",
            _ => "Act I completed."
        };

        public string Testimony =>
            "Elara bound the dying to herself to keep their souls from the plague. Her last record bears the Sacred Order's seal. The Order broke the covenant stone from within. The voices are still here. What will you do with them?";

        public string Epilogue(SoulDecision decision) => decision == SoulDecision.Preserve
            ? "You keep the souls anchored to their names. Ravenwatch will remember every voice. Kael carries Elara's testimony to the living."
            : "You break the last bond. The voices leave the catacombs in silence. Kael carries Elara's testimony to the living.";
    }
}
