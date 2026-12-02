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

        public void EnterDressUp(Transform hostessTransform, DressUpCameraFocus focus = DressUpCameraFocus.FullBody)
        {
            targetHostess = hostessTransform;
            currentFocus = focus;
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
            if (floorCamera != null) floorCamera.enabled = true;
        }

        private void LateUpdate()
        {
            if (!inDressUpMode || targetHostess == null) return;

            Vector3 offset = currentFocus switch
            {
                DressUpCameraFocus.HeadAndFace  => new Vector3(0f, 1.55f, 1.15f),
                DressUpCameraFocus.NeckAndChest => new Vector3(0f, 1.32f, 1.10f),
                DressUpCameraFocus.ArmAndWrist  => new Vector3(0.45f, 1.05f, 1.15f),
                DressUpCameraFocus.Heels        => new Vector3(0f, 0.35f, 1.25f),
                _                               => new Vector3(0f, 1.05f, 2.60f)
            };

            Vector3 lookOffset = currentFocus switch
            {
                DressUpCameraFocus.HeadAndFace  => new Vector3(0f, 1.50f, 0f),
                DressUpCameraFocus.NeckAndChest => new Vector3(0f, 1.28f, 0f),
                DressUpCameraFocus.ArmAndWrist  => new Vector3(0.20f, 1.00f, 0f),
                DressUpCameraFocus.Heels        => new Vector3(0f, 0.20f, 0f),
                _                               => new Vector3(0f, 0.95f, 0f)
            };

            Vector3 targetPos = targetHostess.position + targetHostess.TransformDirection(offset);
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * transitionSpeed);
            Quaternion targetRot = Quaternion.LookRotation((targetHostess.position + lookOffset) - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * transitionSpeed);
        }
    }
}
