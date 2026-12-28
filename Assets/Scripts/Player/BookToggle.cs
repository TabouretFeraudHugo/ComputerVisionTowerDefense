using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BookToggle : MonoBehaviour
{
    public List<GameObject> openBookHUD;
    public List<GameObject> closeBookHUD;

    public void OpenBook()
    {
        foreach(GameObject element in closeBookHUD)
        {
            element.SetActive(false);
        }

        foreach(GameObject element in openBookHUD)
        {
            element.SetActive(true);
        }
    }

    public void CloseBook()
    {
        foreach(GameObject element in closeBookHUD)
        {
            element.SetActive(true);
        }

        foreach(GameObject element in openBookHUD)
        {
            element.SetActive(false);
        }
    }
}
