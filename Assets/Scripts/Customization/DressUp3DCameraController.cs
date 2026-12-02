using UnityEngine;
using CabaretClub.Floor;

namespace CabaretClub.Customization
{
    public enum DressUpCameraFocus
    {
        FullBody,
        HeadAndFace,  // Hairstyle, Tiara, Glasses, Makeup
        NeckAndChest, // Necklace / Choker
        ArmAndWrist,  // Arm Accessories / Gloves
        Heels         // Shoes / Heels
    }

    /// <summary>
    /// Smoothly zooms the 3D Camera onto the Platinum hostess during Dress-Up
    /// depending on which slot (Tiara, Necklace, Arm, Heels, Dress) is being previewed.
    /// </summary>
    public class DressUp3DCameraController : MonoBehaviour
    {
        public Club3DCameraController floorCamera;
        public Transform targetHostess;
        public float transitionSpeed = 6f;

        private bool inDressUpMode = false;
        private DressUpCameraFocus currentFocus = DressUpCameraFocus.FullBody;
        private float orbitYaw = 0f;
        private bool draggingOrbit = false;
        private float lastDragX = 0f;

        public void EnterDressUp(Transform hostessTransform, DressUpCameraFocus focus = DressUpCameraFocus.FullBody)
        {
            targetHostess = hostessTransform;
            currentFocus = focus;
            orbitYaw = 0f;
            inDressUpMode = true;
            if (floorCamera != null) floorCamera.enabled = false;
        }

        public void SetFocus(DressUp3DSlot slot)
        {
            currentFocus = slot switch
            {
                DressUp3DSlot.Hairstyle    => DressUpCameraFocus.HeadAndFace,
                DressUp3DSlot.Tiara        => DressUpCameraFocus.HeadAndFace,
                DressUp3DSlot.Makeup       => DressUpCameraFocus.HeadAndFace,
                DressUp3DSlot.Glasses      => DressUpCameraFocus.HeadAndFace,
                DressUp3DSlot.Earrings     => DressUpCameraFocus.HeadAndFace,
                DressUp3DSlot.Necklace     => DressUpCameraFocus.NeckAndChest,
                DressUp3DSlot.ArmAccessory => DressUpCameraFocus.ArmAndWrist,
                DressUp3DSlot.Stockings    => DressUpCameraFocus.Heels,
                DressUp3DSlot.Heels        => DressUpCameraFocus.Heels,
                _                          => DressUpCameraFocus.FullBody
            };
        }

        public void ExitDressUp()
        {
            inDressUpMode = false;
            draggingOrbit = false;
            if (floorCamera != null) floorCamera.enabled = true;
        }

        private void LateUpdate()
        {
            if (!inDressUpMode || targetHostess == null) return;

            // Drag left half of screen to rotate 360° around the Platinum hostess while zoomed into any slot!
            if (Input.GetMouseButtonDown(0) && Input.mousePosition.x < Screen.width * 0.50f)
            {
                draggingOrbit = true;
                lastDragX = Input.mousePosition.x;
            }
            else if (draggingOrbit && Input.GetMouseButton(0))
            {
                float dx = Input.mousePosition.x - lastDragX;
                lastDragX = Input.mousePosition.x;
                orbitYaw += dx * 0.45f;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                draggingOrbit = false;
            }

            // Negative local X (when hostess is rotated 180° facing camera) shifts camera to World +X so hostess frames cleanly in the OPEN LEFT HALF of the screen!
            Vector3 offset = currentFocus switch
            {
                DressUpCameraFocus.HeadAndFace  => new Vector3(-0.22f, 1.56f, 0.92f),
                DressUpCameraFocus.NeckAndChest => new Vector3(-0.24f, 1.32f, 0.96f),
                DressUpCameraFocus.ArmAndWrist  => new Vector3(-0.40f, 1.05f, 1.15f),
                DressUpCameraFocus.Heels        => new Vector3(-0.28f, 0.35f, 1.25f),
                _                               => new Vector3(-0.55f, 1.02f, 2.35f)
            };

            Vector3 lookOffset = currentFocus switch
            {
                DressUpCameraFocus.HeadAndFace  => new Vector3(-0.20f, 1.54f, 0f),
                DressUpCameraFocus.NeckAndChest => new Vector3(-0.22f, 1.30f, 0f),
                DressUpCameraFocus.ArmAndWrist  => new Vector3(-0.25f, 1.00f, 0f),
                DressUpCameraFocus.Heels        => new Vector3(-0.22f, 0.22f, 0f),
                _                               => new Vector3(-0.48f, 0.96f, 0f)
            };

            Quaternion orbit = Quaternion.Euler(0f, orbitYaw, 0f);
            Vector3 targetPos = targetHostess.position + targetHostess.TransformDirection(orbit * offset);
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * transitionSpeed);
            Quaternion targetRot = Quaternion.LookRotation((targetHostess.position + targetHostess.TransformDirection(lookOffset)) - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * transitionSpeed);
        }
    }
}
