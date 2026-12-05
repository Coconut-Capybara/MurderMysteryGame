/*****************************************************************************
// Script Name : PlayerInteract
// Author : Gabriel Andrews
// Additional Author(s) :
// Creation Date:9/7/26
// Last Modified Date: 11/10/26
//
// Summary : Handles all player input, and changes the cursor state
*****************************************************************************/
using System.Collections;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : MonoBehaviour
{
    [Tooltip("The Main Camera in the scene")]
    [SerializeField] private Camera playerCam;
    InputAction interact;
    [Tooltip("The item being currently held by the player. DO NOT MANUALLY ASSIGN")]
    [SerializeField] private GameObject currentItem;
    [Tooltip("The object that the player cursor is currently over")]
    [SerializeField] private GameObject hoverItem;
    [SerializeField] private bool itemUseLock;
    private GameObject lockedItem;
    private TimeController timeController;
    [Tooltip("Whether the player is currently in a prompt state. DO NOT MANUALLY ASSIGN")]
    [SerializeField] private bool inPrompt;
    [Tooltip("Whether the player is not in a prompt. Make sure this is true before pressing play. " +
        "DO NOT CHANGE IN GAME")]
    public bool inGame;

    [SerializeField] private ItemUseSoundController itemUseSoundController;
    [SerializeField] private ItemNeeded itemNeeded;
    /// <summary>
    /// The current state of the players cursor
    /// </summary>
    public enum CursorState
    {
        None,
        OverObject,
        InInventory,
        HoldingItem,
        OverDoor,
    }
    public CursorState cursorState;
    void Start()
    {
        timeController = GameObject.FindFirstObjectByType<TimeController>();    
        interact = InputSystem.actions.FindAction("Interact");
        itemUseLock = false;
        inGame = true;
        inPrompt = false;       
    }

    /// <summary>
    /// Shoots out ray to update cursor state, and find interactable objects
    /// </summary>
    void Update()
    {
        if (!inPrompt && inGame)
        {
            Vector3 cursorPos = Mouse.current.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(cursorPos);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.GetComponent<ObjectProperties>() != null)
                {
                    if (hit.collider.GetComponent<ObjectProperties>().isGrabbable ||
                        hit.collider.GetComponent<ObjectProperties>().isInteractable ||
                        hit.collider.GetComponent<ObjectProperties>().canUseOn)
                    {
                        if (cursorState is not (CursorState.InInventory or CursorState.HoldingItem)
                            && hit.collider.GetComponent<DoorScript>() == null)
                        {
                            cursorState = CursorState.OverObject;
                        }
                    }
                    if (hit.collider.GetComponent<DoorScript>() != null && cursorState is not (CursorState.InInventory
                         or CursorState.HoldingItem))
                    {
                        cursorState = CursorState.OverDoor;
                    }
                }
                else if (hit.collider.GetComponent<ObjectProperties>() == null && cursorState is not (CursorState.InInventory
                         or CursorState.HoldingItem) && hit.collider.gameObject.layer == 8)
                {
                    cursorState = CursorState.OverDoor;
                    
                }
                else if (hit.collider.GetComponent<ObjectProperties>() == null && cursorState is not (CursorState.InInventory
                         or CursorState.HoldingItem))
                {
                    cursorState = CursorState.None;
                    GameObject.FindFirstObjectByType<ItemInspections>().HideItemDescPanel();
                }
            }
            else if (cursorState is not (CursorState.InInventory or CursorState.HoldingItem))
            {
                cursorState = CursorState.None;
                GameObject.FindFirstObjectByType<ItemInspections>().HideItemDescPanel();
            }

            if (interact.WasPressedThisFrame() && cursorState == CursorState.OverObject)
            {
                Interact(hit.collider.gameObject);
                
            }
            if (interact.WasPressedThisFrame() && cursorState == CursorState.InInventory)
            {
                if(currentItem != null)
                {
                    currentItem.GetComponent<InventoryItemScript>().SetIsGrabbed();
                    GameObject.FindFirstObjectByType<ItemInspections>().HideItemDescPanel();
                    cursorState = CursorState.HoldingItem;
                }
            }
            if (interact.WasReleasedThisFrame() && cursorState == CursorState.HoldingItem)
            {
                ItemUsageCheck(hit.collider.gameObject, currentItem);
                currentItem.GetComponent<InventoryItemScript>().ReturnToPos();
                currentItem = null;
                cursorState = CursorState.None;
            }
            if (interact.WasPressedThisFrame() && cursorState == CursorState.OverDoor &&
                hit.collider.gameObject != null)
            {
                DoorCheck();
            }
        }
    }
    /// <summary>
    /// Checks if the player clicked a door
    /// </summary>
    private void DoorCheck()
    {
        Vector3 cursorPos = Mouse.current.position.ReadValue();
        Ray ray = playerCam.ScreenPointToRay(cursorPos);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            if(hit.collider.GetComponent<DoorScript>() != null)
            {
                hit.collider.GetComponent<DoorScript>().DoorLogic();
            }
        }
    }
    /// <summary>
    /// checks if the player used an item on another item
    /// </summary>
    /// <param name="_hoverItem"></param>
    /// <param name="_currentItem"></param>
    private void ItemUsageCheck(GameObject _hoverItem, GameObject _currentItem)
    {
        if(_hoverItem.GetComponent<ObjectProperties>() != null)
        {
            if (_hoverItem.GetComponent<ObjectProperties>().canUseOn)
            {
                hoverItem = _hoverItem;
                lockedItem = _currentItem;
                int itemIndex = 0;
                if (hoverItem.GetComponent<ItemNeeded>().ItemValid(_currentItem))
                {
                    itemUseLock = true;
                    
                    for(int i = 0; i < hoverItem.GetComponent<ItemNeeded>().itemNeeded.Length; i++)
                    {
                        if(_currentItem.GetComponent<InventoryItemScript>().GetItemId()
                            == hoverItem.GetComponent<ItemNeeded>().itemNeeded[i].
                            GetComponent<InventoryItemScript>().GetItemId())
                        {
                            itemIndex = i;
                        }
                    }
                    if (hoverItem.GetComponent<ObjectProperties>().timeUsage[itemIndex] > 0 && 
                        !hoverItem.GetComponent<ObjectProperties>().timeLock)
                    {
                        TimeCheck();
                    }
                    
                    else
                    {
                        hoverItem.GetComponent<ItemNeeded>().ItemUsage(_currentItem);
                        if (_hoverItem.GetComponent<ObjectProperties>().givesPrompt)
                        {
                            if (_hoverItem.GetComponent<ItemNeeded>().animationPlaying)
                            {
                                SetInGame(false);
                                SetInPrompt(true);
                                StartCoroutine(WaitKnifeAnim(_hoverItem.GetComponent<ItemNeeded>(),
                                    _hoverItem, itemIndex));
                            }
                            else
                            {
                                GetComponent<TextPrompts>().ShowPrompt(_hoverItem.GetComponent<ObjectProperties>()
                                    .resultsText[itemIndex]);
                            }

                            //if(hoverItem.GetComponent<ObjectProperties>().audioSource != null &&
                            //GetComponent<TextPrompts>().ShowPrompt(_hoverItem.GetComponent<ObjectProperties>()
                            //    .resultsText[itemIndex]);
                            if(_hoverItem.GetComponent<ObjectProperties>().itemUseSounds.Length > 0)
                            {
                                if (hoverItem.GetComponent<ObjectProperties>().audioSource != null &&
                                hoverItem.GetComponent<ObjectProperties>().itemUseSounds[itemIndex] != null)
                                {
                                    itemUseSoundController.PlayItemSound(hoverItem.GetComponent<ObjectProperties>().itemUseSounds[itemIndex]);
                                }
                            }
                            itemUseLock = false;
                        }
                        itemUseLock = false;
                    }
                }
            }
        }
        

    }

    private IEnumerator WaitKnifeAnim(ItemNeeded itemNeeded, GameObject hoverItem, int itemIndex)
    {
        while (itemNeeded.animationPlaying)
        {
            yield return new WaitForSeconds(0.1f);
        }
        GetComponent<TextPrompts>().ShowPrompt(hoverItem.GetComponent<ObjectProperties>()
            .resultsText[itemIndex]);
    }

    /// <summary>
    /// Performs objects interaction, when interacted with
    /// </summary>
    private void Interact(GameObject item)
    {
        hoverItem = item;
        if (item.GetComponent<ObjectProperties>().isHardEvidence)
        {
            item.SetActive(false);      
            item.SetActive(false);   
            if(item.GetComponent<HardEvidenceProperties>() != null)
            {
                item.GetComponent<HardEvidenceProperties>().HardEvidenceSequence(item);
            }
        }
        else if (item.GetComponent<ObjectProperties>().isGrabbable)
        {
            if(item.GetComponent<ObjectProperties>().timeUsage[0] > 0)
            {            
                TimeCheck();
            }
            
            else
            {
                item.GetComponent<GrabbableObject>().Collected();
                if (item.GetComponent<ObjectProperties>().givesPrompt)
                {
                    GetComponent<TextPrompts>().ShowPrompt(item.GetComponent<ObjectProperties>()
                        .resultsText[0]);
                }
            }
        }
        else if (item.GetComponent<ObjectProperties>().isInteractable)
        {
            if (item.GetComponent<ObjectProperties>().audioSource != null
                                && item.GetComponent<ObjectProperties>().interactSound != null)
            {
                item.GetComponent<ObjectProperties>().audioSource.clip = 
                    item.GetComponent<ObjectProperties>().interactSound;
                item.GetComponent<ObjectProperties>().audioSource.Play();
            }


            if(item.GetComponent<ObjectProperties>().timeUsage[0] > 0 && !hoverItem.GetComponent<ObjectProperties>().timeLock)
            {
                
                TimeCheck();    
            }
            else
            {                
                if (item.GetComponent<ObjectProperties>().givesPrompt)
                {
                    GetComponent<TextPrompts>().ShowPrompt(item.GetComponent<ObjectProperties>()
                        .resultsText[0]);
                    if(item.GetComponent<ObjectProperties>().interactSound != null &&
                        item.GetComponent<ObjectProperties>().audioSource != null)
                    {
                        itemUseSoundController.PlayInteractSound(item.GetComponent<ObjectProperties>().interactSound);
                    }
                }
                
                item.GetComponent<NoItemInteractions>().NoItemFunciton();
            }
        }
        
    }
    public GameObject GetCurrentItem()
    {
        return currentItem;
    }
    public void SetCurrentItem(GameObject item)
    {
        currentItem = item; 
    }
    /// <summary>
    /// Turns on time panel
    /// </summary>
    private void TimeCheck()
    {
        //GameObject fuckassRock = FindAnyObjectByType<RockScript>().gameObject;
        //fuckassRock.GetComponent<ObjectProperties>().timeUsage[0] = 5;
        GameObject.FindFirstObjectByType<ItemInspections>().HideItemDescPanel();
        timeController.PassTimePanel(hoverItem,currentItem);
        cursorState = CursorState.None;
        GameObject.FindFirstObjectByType<FollowPlayerCursor>().ResetCube();
        inPrompt = true;
    }
    /// <summary>
    /// Confirms the player wants to pass time
    /// </summary>
    public void TimeConfirm()
    {
        inPrompt = false;
        timeController.YesButton();
        hoverItem.GetComponent<ObjectProperties>().timeUsage[timeController.index] = 0;
        
        if (itemUseLock)
        {
            ItemUsageCheck(hoverItem, lockedItem);
            itemUseLock = false;    
            if (!hoverItem.GetComponent<ObjectProperties>().disableTimeLock)
            {
                hoverItem.GetComponent<ObjectProperties>().timeLock = true;
            }

        }
        else
        {
            if (!hoverItem.GetComponent<ObjectProperties>().disableTimeLock)
            {
                hoverItem.GetComponent<ObjectProperties>().timeLock = true;
            }
            
            Interact(hoverItem);
            if (hoverItem.GetComponent<RockScript>() != null)
            {
                hoverItem.GetComponent<ObjectProperties>().givesPrompt = false;
            }
            else if(hoverItem.GetComponent<CopController>() != null)
            {
                hoverItem.GetComponent<ObjectProperties>().givesPrompt = true;
                hoverItem.GetComponent<ObjectProperties>().timeUsage[0] = 
                    hoverItem.GetComponent<ObjectProperties>().disableTimeLockTime;
                hoverItem.GetComponent<CopController>().UpdateTimePrompt(hoverItem.GetComponent<ObjectProperties>());
            }
              
        }
        timeController.index = 0;
    }

    public void HidePrompt()
    {
       GameObject.FindFirstObjectByType<TextPrompts>().HidePrompt();
    }
    public void SetInGame(bool _inGame)
    {
        inGame = _inGame;   
    }
    public bool GetInGame()
    {
        return inGame;
    }
    public void SetInPrompt(bool _inPrompt)
    {
        inPrompt = _inPrompt;
    }
    public bool GetInPrompt()
    {
        return inPrompt;    
    }
    public void UnlockItemUse()
    {
        itemUseLock = false;    
    }

}
