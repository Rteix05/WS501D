/*
 Extension Cinemachine : décale la caméra en hauteur (repère du monde) après le placement sur le rail.
 ToyCameraManager règle « offset » à partir de la hauteur du DERNIER SOL touché par les jouets, jamais de leur
 hauteur en plein saut : la caméra ne monte que quand on change vraiment de plateforme (bureau, commode…).
*/
using Unity.Cinemachine;
using UnityEngine;

[AddComponentMenu("Cinemachine/Proto25D/Toy Height Offset")]
public class ToyHeightOffset : CinemachineExtension
{
    [Tooltip("Décalage vertical appliqué (m), piloté par ToyCameraManager")]
    public float offset;

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage == CinemachineCore.Stage.Body) state.RawPosition += Vector3.up * offset;
    }
}
