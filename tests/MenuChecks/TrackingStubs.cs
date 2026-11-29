using System.Collections.Generic;
using UnityEngine;
// Managed stand-ins allow the actual index to run without starting Unity.
class TrackingTransform {public Vector3 position;}
class TrackingName {public string m_DisplayName;}
class Character
{
    public int Identity;public TrackingName m_CharacterCustomisation=new TrackingName();
    public int GetInstanceID(){return Identity;}
}
class Player:Character {public TrackingTransform transform=new TrackingTransform();}
class Item {public int ItemDataID;}
class ItemContainer
{
    public delegate void ItemContainerChangedEvent();
    public ItemContainerChangedEvent OnItemsChangedEvent;
    public Character Owner;
    public readonly List<Item> Items=new List<Item>(),Hidden=new List<Item>();
    public int Reads;
    public Character GetCharacterOwner(){return Owner;}
    public int GetItemCount(){return Items.Count;}
    public int GetHiddenItemCount(){return Hidden.Count;}
    public Item GetItem(int i){Reads++;return Items[i];}
    public Item GetHiddenItem(int i){Reads++;return Hidden[i];}
}
class DeskInteraction
{
    public static readonly List<DeskInteraction> Inmates=new List<DeskInteraction>(),Players=new List<DeskInteraction>();
    public int Identity;public Character Owner;public ItemContainer m_LinkedItemContainer;
    public TrackingTransform transform=new TrackingTransform();
    public int GetInstanceID(){return Identity;}
    public Character GetOwner(){return Owner;}
    public static List<DeskInteraction> GetInmateDesks(){return Inmates;}
    public static List<DeskInteraction> GetPlayerDesks(){return Players;}
}
