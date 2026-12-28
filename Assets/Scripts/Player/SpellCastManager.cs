using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;

public class SpellCastManager : MonoBehaviour
{
    public InputActionReference castLeft;
    public InputActionReference castRight;

    public GameObject book;

    private SpellsManager spellsManager;

    private List<int> Barriere = new List<int> { 1 };
    private List<int> Barriere_Thorns = new List<int> { 1,4 };
    private List<int> Heal = new List<int> { 1,3 };
    private List<int> Guardian = new List<int> { 1,1,1,6 };
    private List<int> Heal_Up = new List<int> { 1,3,5 };
    private List<int> Shoot = new List<int> { 2 };
    private List<int> Shoot_Double = new List<int> { 2,2 };
    private List<int> Shoot_Triple = new List<int> { 2,2,2 };
    private List<int> Arrow = new List<int> { 2,4 };
    private List<int> Explosion = new List<int> { 2,3 };
    private List<int> Ice_Rain = new List<int> { 2,2,2,4 };
    private List<int> Laser = new List<int> { 2,4,4,5 };
    private List<int> Shocking_Ground = new List<int> { 2,3,6 };
    private List<int> Apocalypse = new List<int> { 2,2,2,3,4,5,6 };

    // Start is called before the first frame update
    void Start()
    {
        spellsManager = gameObject.transform.GetComponent<SpellsManager>();
    }

    void OnEnable()
    {
        castLeft.action.performed += OnCastLeftPerformed;
        castRight.action.performed += OnCastRightPerformed;
        castLeft.action.Enable();
        castRight.action.Enable();
    }

    void OnDisable()
    {
        castLeft.action.performed -= OnCastLeftPerformed;
        castRight.action.performed -= OnCastRightPerformed;
        castLeft.action.Disable();
        castRight.action.Disable();
    }

    private void OnCastLeftPerformed(InputAction.CallbackContext context)
    {
        if (book.activeSelf == false)
        {
            CastASpellLeft();
        }
    }

    private void OnCastRightPerformed(InputAction.CallbackContext context)
    {
        if (book.activeSelf == false)
        { 
            CastASpellRight();
        }
    }


    void CastASpellLeft()
    {
        Debug.Log("left");

        if (spellsManager.spellsBuffer.SequenceEqual(Barriere))
        {
            Debug.Log("cast barriere");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Barriere_Thorns))
        {
            Debug.Log("cast thorns");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Heal))
        {
            Debug.Log("cast heal");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Guardian))
        {
            Debug.Log("cast guardian");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Heal_Up))
        {
            Debug.Log("cast heal up");
        }

        ClearBook();
    }

    void CastASpellRight()
    {
        Debug.Log("right");

        if (spellsManager.spellsBuffer.SequenceEqual(Shoot))
        {
            Debug.Log("cast shoot");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Shoot_Double))
        {
            Debug.Log("cast shoot double");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Shoot_Triple))
        {
            Debug.Log("cast shoot triple");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Arrow))
        {
            Debug.Log("cast arrow");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Explosion))
        {
            Debug.Log("cast explosion");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Ice_Rain))
        {
            Debug.Log("cast ice rain");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Laser))
        {
            Debug.Log("cast laser");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Shocking_Ground))
        {
            Debug.Log("cast shocking ground");
        }
        else if (spellsManager.spellsBuffer.SequenceEqual(Apocalypse))
        {
            Debug.Log("cast apocalypse");
        }

        ClearBook();
    }

    void ClearBook()
    {
        spellsManager.spellsBuffer.Clear();
    }
}
