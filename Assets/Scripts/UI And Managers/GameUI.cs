using UnityEngine;

public class GameUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject helpPanel; 

    void Start()
    {
        if (helpPanel != null)
        {
            helpPanel.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.O) || Input.GetKeyDown(KeyCode.F1))
        {
            ToggleHelp();
        }
    }

    private void ToggleHelp()
    {
        if (helpPanel != null)
        {
            helpPanel.SetActive(!helpPanel.activeSelf);
        }
    }
}