using UnityEngine;

namespace VillaDelChef.Validation
{
    /// <summary>
    /// Test script to run Vicuña QA validation on scene start.
    /// </summary>
    public class TestVicunaQA : MonoBehaviour
    {
        private void Awake()
        {
            Debug.Log("=== INICIANDO VALIDACIÓN QA DE VICUÑA ===");
            new VicuñaCityQAValidator().RunAllChecks();
            Debug.Log("=== VALIDACIÓN QA DE VICUÑA COMPLETADA ===");
        }
    }
}
