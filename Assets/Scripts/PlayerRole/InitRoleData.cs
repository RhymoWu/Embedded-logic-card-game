using System.Collections.Generic;
using UnityEngine;
using CardGame.Data;

[CreateAssetMenu(menuName = "Card/Role Data")]
public class InitRoleData : ScriptableObject
{
    public string roleId;
    public string roleName;

    [Header("Visual")]
    public Sprite roleSprite;

    [Header("Base Stats")]
    public int initialMaxHp = 50;

    [Header("Draw Rules")]
    public int drawPerTurn = 5;
    public int maxHandCount = 8;

    [Header("Energy Rules")]
    public int initialMaxMp = 3;

    [Header("Starting Deck")]
    public List<CardData> startingDeck;
}
