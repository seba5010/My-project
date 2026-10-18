using UnityEngine;
using VillaDelChef.Validation;

public class TestVicunaValidation : MonoBehaviour
{
    void Start()
    {
        Debug.Log("=== Starting Vicuña City Validation Test ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== Validation Test Finished ===");
    }
}