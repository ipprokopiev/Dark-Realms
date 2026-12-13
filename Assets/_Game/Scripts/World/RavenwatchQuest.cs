using UnityEngine;

namespace DarkRealms
{
    public enum QuestStage { MeetKael, ClearWatchstone, ExploreCrypt, ReturnSeal, Complete }

    [CreateAssetMenu(menuName = "Dark Realms/Ravenwatch Quest")]
    public sealed class RavenwatchQuest : ScriptableObject
    {
        [field: SerializeField] public string Title { get; private set; } = "A Light Below Ravenwatch";
        [field: SerializeField, TextArea] public string Opening { get; private set; } =
            "The dead have taken our road. Clear the Watchstone and follow its light into the crypt. Bring back Ravenwatch's seal.";
        [field: SerializeField, TextArea] public string Report { get; private set; } =
            "You found the seal. Now we can close the inner gate before the rest of the dead reach the camp.";
        [field: SerializeField, Min(0)] public int RewardExperience { get; private set; } = 80;

        public string Objective(QuestStage stage) => stage switch
        {
            QuestStage.MeetKael => "Speak to Kael Draven in camp.",
            QuestStage.ClearWatchstone => "Find the Watchstone and defeat its guardians.",
            QuestStage.ExploreCrypt => "Enter the crypt and recover the Ravenwatch Seal.",
            QuestStage.ReturnSeal => "Bring the seal back to Kael Draven.",
            _ => "The Ravenwatch Seal is safe."
        };
    }
}
