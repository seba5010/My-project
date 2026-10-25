using System.Collections.Generic;

namespace VillaDelChef.Save
{
    // SaveData is partial in the existing game. Public fields are serialized by Unity JsonUtility.
    // Adding a partial keeps existing SaveData intact while extending saves compatibly.
    public partial class SaveData
    {
        public List<string> nicoCollectedMiracleFragmentIds = new List<string>();
        public bool nicoThreeCrystalsCollarGranted = false;
    }
}
