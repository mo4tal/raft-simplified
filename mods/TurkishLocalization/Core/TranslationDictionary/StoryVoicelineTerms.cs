using System.Collections.Generic;

namespace RaftSimplified.TurkishLocalization.Core.TranslationDictionary;

internal static partial class StoryVoicelineTerms
{
    public static void Populate(Dictionary<string, string> d)
    {
        PopulateRadioTower(d);
        PopulateVasagatan(d);
        PopulateBalboaIsland(d);
        PopulateCaravanIsland(d);
        PopulateTangaroa(d);
        PopulateVaruna(d);
        PopulateTemperance(d);
        PopulateSurvivors(d);
        PopulateUtopiaStoryAndBosses(d);
        PopulateUtopiaCitizens(d);
    }
}
