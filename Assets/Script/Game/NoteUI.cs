using UnityEngine;
using TMPro;

public class NoteUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject panel;
    public TMP_Text text;

    private bool isOpen;

    private void Start()
    {
        if (panel == null) panel = gameObject;
        panel.SetActive(false);
    }

    public void Open(string poemText)
    {
        isOpen = true;
        if (text != null) text.text = poemText;
        if (panel != null) panel.SetActive(true);
    }

    public void Close()
    {
        isOpen = false;
        if (panel != null) panel.SetActive(false);
    }

    private void Update()
    {
        if (!isOpen) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
            Close();
    }
}