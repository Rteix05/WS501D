/*
 Clé secrète (K1 à K3 de chaque pièce) : elle tourne et flotte ; le jouet la ramasse en passant dessus.
 Le compte par pièce est affiché par ToyPartyManager.
*/
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ToyKey : MonoBehaviour
{
    public string room = "";
    public string label = "Clé";
    public static readonly Dictionary<string, (int got, int total)> Count = new Dictionary<string, (int, int)>();
    Vector3 basePos; bool taken; float vanish = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => Count.Clear();
    void Start()
    {
        basePos = transform.position;
        Count[room] = Count.TryGetValue(room, out var c) ? (c.got, c.total + 1) : (0, 1);
    }
    void OnTriggerEnter(Collider other)
    {
        if (taken || !other.GetComponentInParent<Proto25DPlayer>()) return;
        taken = true; var c = Count[room]; Count[room] = (c.got + 1, c.total);
        ToyPartyManager.Notify($"CLÉ ! {label}  ({c.got + 1}/{c.total})");
    }
    void Update()
    {
        transform.Rotate(Vector3.up, 120f * Time.deltaTime, Space.World);
        if (!taken) { transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.01f; return; }
        vanish = Mathf.MoveTowards(vanish, 0f, Time.deltaTime * 4f);
        transform.position += Vector3.up * Time.deltaTime * 0.3f; transform.localScale = Vector3.one * vanish * 0.04f;
        if (vanish <= 0f) gameObject.SetActive(false);
    }
}
