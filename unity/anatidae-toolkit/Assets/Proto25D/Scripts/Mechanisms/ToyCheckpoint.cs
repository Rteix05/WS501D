/*
 Point de reprise à l'entrée de chaque pièce : en passant, il devient le point de départ du jouet
 (retour après une chute ou à 0 PV) et affiche le nom de la pièce.
*/
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ToyCheckpoint : MonoBehaviour
{
    public string roomName = "";
    public Vector3 respawn;
    void OnTriggerEnter(Collider other)
    {
        var p = other.GetComponentInParent<Proto25DPlayer>(); if (!p || p.spawn == respawn) return;
        p.spawn = respawn;
        ToyPartyManager.Notify(roomName);
    }
}
