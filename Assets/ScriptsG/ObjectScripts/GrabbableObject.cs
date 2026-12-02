/*****************************************************************************
// Script Name : GrabbableObject
// Author : Gabriel Andrews
// Additional Author(s) :
// Creation Date:9/7/26
// Last Modified Date: 12/1/26
//
// Summary : Put this script on an item you want to be added to the players
inventory
*****************************************************************************/
using UnityEngine;
public class GrabbableObject : MonoBehaviour
{
    [Tooltip("The in game object that will give the player this item")]
    [SerializeField] private GameObject itemIconGO;

    [Tooltip("Inventory Canvas")]
    [SerializeField] private GameObject canvas;
    private Vector2 iconPos;
    private AudioSource audioSource;
    [SerializeField] AudioClip grabAudio;
    /// <summary>
    /// handles inventory logic
    /// </summary>
    public void Collected()
    {
        if(grabAudio != null)
        {
            audioSource = FindFirstObjectByType<Camera>().gameObject.GetComponent<AudioSource>();
            audioSource.clip = grabAudio;
            audioSource.Play();
        }
        gameObject.SetActive(false);    
        GameObject.FindFirstObjectByType<AddToInventory>().AddItem(this.gameObject);   
    }
    /// <summary>
    /// Converts the in game object to an inventory item
    /// </summary>
    /// <returns></returns>
    public void MoveIcon()
    {       
        GameObject itemIcon = Instantiate(itemIconGO,iconPos,Quaternion.identity);
        itemIcon.GetComponent<InventoryItemScript>().SetOrgin(iconPos);
        itemIcon.transform.SetParent(canvas.transform, false);
        itemIcon.GetComponent<InventoryItemScript>().SetValid();
    }
    public void SetIconPos(Vector2 input)
    {
        iconPos = input;
    }
}
