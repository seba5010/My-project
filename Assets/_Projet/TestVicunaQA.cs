using UnityEngine;
using VillaDelChef.Validation;

public class TestVicunaQA : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("=== Starting Vicuña QA from test scene ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== QA Finished ===");
    }
}