using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [Header("Leaga aici Panel-ul creat")]
    public GameObject helpPanel; // Panoul cu textul

    void Start()
    {
        // La pornirea jocului, ascundem meniul ca sa nu deranjeze
        if (helpPanel != null)
        {
            helpPanel.SetActive(false);
        }
    }

    void Update()
    {
        // Daca apasam tasta 'O' (Options) sau F1
        if (Input.GetKeyDown(KeyCode.O) || Input.GetKeyDown(KeyCode.F1))
        {
            ToggleHelp();
        }
    }

    void ToggleHelp()
    {
        if (helpPanel != null)
        {
            // Inversam starea (daca e aprins il stinge, daca e stins il aprinde)
            bool isActive = helpPanel.activeSelf;
            helpPanel.SetActive(!isActive);
        }
    }
}