using UnityEngine;

public class CardFlip : MonoBehaviour
{
    [Header("Card Side")]
    [SerializeField] private bool faceDown = false;

    [Header("Card Visuals")]
    [SerializeField] private GameObject front;
    [SerializeField] private GameObject back;

    public bool FaceDown => faceDown;

    private bool previousFaceDown;

    private void Awake()
    {
        previousFaceDown = faceDown;
        ApplySide();
    }

    private void Update()
    {
        if (previousFaceDown != faceDown)
        {
            previousFaceDown = faceDown;
            ApplySide();
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ApplySide();
    }

    public void Flip()
    {
        SetFaceDown(!faceDown);
    }

    public void SetFaceDown(bool value)
    {
        faceDown = value;
        previousFaceDown = faceDown;
        ApplySide();
    }

    private void ApplySide()
    {
        if (front != null)
            front.SetActive(!faceDown);

        if (back != null)
            back.SetActive(faceDown);
    }
}