using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// ЛР3, завдання 1: переміщення об'єкта пальцем.
/// Вішається на XR Origin.
/// Began  -> ScreenPointToRay + Physics.Raycast: чи натиснули на об'єкт.
/// Moved  -> ARRaycastManager.Raycast по площинах, об'єкт їде за пальцем.
/// Ended  -> вибір скидається.
/// </summary>
public class ObjectDragController : MonoBehaviour
{
    public Camera arCamera;                  
    public ARRaycastManager raycastManager;  

    private GameObject selectedObject;       
    private Vector2 touchPosition;           

    private PlaceOrMoveObject placer;
    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private void OnEnable()  => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    private void Awake()
    {
        if (arCamera == null) arCamera = Camera.main;
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        placer = GetComponent<PlaceOrMoveObject>();
    }

    private void Update()
    {
        if (Touch.activeTouches.Count != 1)
        {
            selectedObject = null;
            return;
        }

        Touch touch = Touch.activeTouches[0];
        touchPosition = touch.screenPosition;

        if (touch.phase == TouchPhase.Began)
        {

            if (PlaceOrMoveObject.IsOverUI(touchPosition))
                return;

            Ray ray = arCamera.ScreenPointToRay(touchPosition);
            if (Physics.Raycast(ray, out RaycastHit hitObject))
            {
                FoodObject food = hitObject.collider.GetComponentInParent<FoodObject>();
                bool isSelected = food != null && placer != null && food.gameObject == placer.SpawnedObject;
                FollowCamera follow = food != null ? food.GetComponent<FollowCamera>() : null;
                bool isFollowing = follow != null && follow.isFollowing;

                // Тягнути можна лише вибраний об'єкт і лише коли він не слідує за камерою
                if (isSelected && !isFollowing)
                    selectedObject = food.gameObject;
            }
        }

        if (touch.phase == TouchPhase.Moved && selectedObject != null)
        {
            if (raycastManager.Raycast(touchPosition, hits, TrackableType.Planes))
            {
                Pose hitPose = hits[0].pose;
                selectedObject.transform.position = hitPose.position;
            }
        }

        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            selectedObject = null;
        }
    }
}
