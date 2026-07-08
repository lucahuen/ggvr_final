using UnityEngine;
using System.Collections;

/// <summary>
/// Controls the currently visible magic book spread and coordinates page-turn animation.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookPageController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Magic book controller used to block page changes while the book is closed.")]
    [SerializeField] private MagicBookController bookController;

    [Tooltip("Page turn animation view. Assign the PageTurn object with MagicBookPageTurnView.")]
    [SerializeField] private MagicBookPageTurnView pageTurnView;

    [Tooltip("Static left page content anchor. Content for the visible left page is spawned here.")]
    [SerializeField] private Transform leftPageContentAnchor;

    [Tooltip("Static right page content anchor. Content for the visible right page is spawned here.")]
    [SerializeField] private Transform rightPageContentAnchor;

    [Header("Spreads")]
    [Tooltip("Book spreads. Each element represents one open-book view: left page prefab and right page prefab.")]
    [SerializeField] private MagicBookPageSpread[] spreads;

    [Tooltip("Spread index shown when the book starts. 0 means the first spread.")]
    [Min(0)]
    [SerializeField] private int startSpreadIndex = 0;

    [Header("Spawn Adjustment")]
    [Tooltip("Local offset applied to every static page content prefab after it is spawned under a page anchor. Use this to lift content slightly above the page surface.")]
    [SerializeField] private Vector3 pageContentLocalOffset = new Vector3(0f, 0.001f, 0f);

    [Header("Turn Static Page Timing")]
    [Tooltip("Delay before the newly revealed static page content appears during a page turn.")]
    [Min(0f)]
    [SerializeField] private float newStaticPageRevealDelay = 0.08f;

    [Tooltip("How much earlier the old static page content is cleared before the turn animation fully completes.")]
    [Min(0f)]
    [SerializeField] private float oldStaticPageClearLeadTime = 0.1f;

    private Coroutine staticPageTimingCoroutine;

    private int currentSpreadIndex;
    private GameObject currentLeftPageContent;
    private GameObject currentRightPageContent;

    
    public int CurrentSpreadIndex => currentSpreadIndex;
    public int SpreadCount => spreads != null ? spreads.Length : 0;

    /// <summary>
    /// Initializes the first visible spread.
    /// </summary>
    private void Start()
    {
        if (SpreadCount == 0)
            return;

        currentSpreadIndex = WrapIndex(startSpreadIndex);
        ShowSpreadInstant(currentSpreadIndex);
    }

    /// <summary>
    /// Shows the next spread with a right-page turn animation.
    /// </summary>
    public void ShowNextSpread()
    {
        if (!CanChangeSpread())
            return;

        int targetIndex = WrapIndex(currentSpreadIndex + 1);

        if (targetIndex == currentSpreadIndex)
            return;

        TurnToSpread(targetIndex, MagicBookPageTurnDirection.Next);
    }

    /// <summary>
    /// Shows the previous spread with a left-page turn animation.
    /// </summary>
    public void ShowPreviousSpread()
    {
        if (!CanChangeSpread())
            return;

        int targetIndex = WrapIndex(currentSpreadIndex - 1);

        if (targetIndex == currentSpreadIndex)
            return;

        TurnToSpread(targetIndex, MagicBookPageTurnDirection.Previous);
    }

    /// <summary>
    /// Shows a spread immediately without playing a turn animation.
    /// </summary>
    /// <param name="spreadIndex">The spread index to show.</param>
    public void ShowSpread(int spreadIndex)
    {
        if (SpreadCount == 0)
            return;

        if (pageTurnView != null && pageTurnView.IsTurning)
            return;

        ShowSpreadInstant(spreadIndex);
    }

    /// <summary>
    /// Starts a turn animation toward the target spread.
    /// </summary>
    /// <param name="targetIndex">The target spread index.</param>
    /// <param name="direction">The page turn direction.</param>
    private void TurnToSpread(int targetIndex, MagicBookPageTurnDirection direction)
    {
        if (pageTurnView == null)
        {
            ShowSpreadInstant(targetIndex);
            return;
        }

        StopStaticPageTiming();

        MagicBookPageSpread currentSpread = spreads[currentSpreadIndex];
        MagicBookPageSpread targetSpread = spreads[targetIndex];

        GameObject turningFrontContent;
        GameObject turningBackContent;

        if (direction == MagicBookPageTurnDirection.Next)
        {
            turningFrontContent = currentSpread.RightPagePrefab;
            turningBackContent = targetSpread.LeftPagePrefab;

            SetLeftPageContent(currentSpread.LeftPagePrefab);
            ClearRightPageContent();

            staticPageTimingCoroutine = StartCoroutine(
                ApplyNextStaticPageTiming(currentSpread, targetSpread));
        }
        else
        {
            turningFrontContent = currentSpread.LeftPagePrefab;
            turningBackContent = targetSpread.RightPagePrefab;

            ClearLeftPageContent();
            SetRightPageContent(currentSpread.RightPagePrefab);

            staticPageTimingCoroutine = StartCoroutine(
                ApplyPreviousStaticPageTiming(currentSpread, targetSpread));
        }

        bool started = pageTurnView.TryStartTurn(
            direction,
            turningFrontContent,
            turningBackContent,
            () =>
            {
                StopStaticPageTiming();
                ShowSpreadInstant(targetIndex);
            });

        if (!started)
        {
            StopStaticPageTiming();
            ShowSpreadInstant(targetIndex);
        }
    }

    /// <summary>
    /// Applies delayed static page changes during a next-page turn.
    /// </summary>
    /// <param name="currentSpread">The currently visible spread.</param>
    /// <param name="targetSpread">The target spread.</param>
    private IEnumerator ApplyNextStaticPageTiming(
        MagicBookPageSpread currentSpread,
        MagicBookPageSpread targetSpread)
    {
        float turnDuration = pageTurnView.TurnDuration;
        float clearDelay = Mathf.Max(0f, turnDuration - oldStaticPageClearLeadTime);

        yield return new WaitForSeconds(newStaticPageRevealDelay);
        SetRightPageContent(targetSpread.RightPagePrefab);

        float remainingDelay = Mathf.Max(0f, clearDelay - newStaticPageRevealDelay);

        yield return new WaitForSeconds(remainingDelay);
        ClearLeftPageContent();

        staticPageTimingCoroutine = null;
    }

    /// <summary>
    /// Applies delayed static page changes during a previous-page turn.
    /// </summary>
    /// <param name="currentSpread">The currently visible spread.</param>
    /// <param name="targetSpread">The target spread.</param>
    private IEnumerator ApplyPreviousStaticPageTiming(
        MagicBookPageSpread currentSpread,
        MagicBookPageSpread targetSpread)
    {
        float turnDuration = pageTurnView.TurnDuration;
        float clearDelay = Mathf.Max(0f, turnDuration - oldStaticPageClearLeadTime);

        yield return new WaitForSeconds(newStaticPageRevealDelay);
        SetLeftPageContent(targetSpread.LeftPagePrefab);

        float remainingDelay = Mathf.Max(0f, clearDelay - newStaticPageRevealDelay);

        yield return new WaitForSeconds(remainingDelay);
        ClearRightPageContent();

        staticPageTimingCoroutine = null;
    }

    /// <summary>
    /// Stops the active delayed static page timing routine.
    /// </summary>
    private void StopStaticPageTiming()
    {
        if (staticPageTimingCoroutine == null)
            return;

        StopCoroutine(staticPageTimingCoroutine);
        staticPageTimingCoroutine = null;
    }

    /// <summary>
    /// Clears the current left static page content.
    /// </summary>
    private void ClearLeftPageContent()
    {
        ClearAnchor(leftPageContentAnchor);
    }

    /// <summary>
    /// Clears the current right static page content.
    /// </summary>
    private void ClearRightPageContent()
    {
        ClearAnchor(rightPageContentAnchor);
    }

    /// <summary>
    /// Removes all child objects from an anchor.
    /// </summary>
    /// <param name="anchor">The anchor to clear.</param>
    private static void ClearAnchor(Transform anchor)
    {
        if (anchor == null)
            return;

        for (int i = anchor.childCount - 1; i >= 0; i--)
            Destroy(anchor.GetChild(i).gameObject);
    }

    /// <summary>
    /// Shows one spread immediately.
    /// </summary>
    /// <param name="spreadIndex">The spread index to show.</param>
    private void ShowSpreadInstant(int spreadIndex)
    {
        if (SpreadCount == 0)
            return;

        int wrappedIndex = WrapIndex(spreadIndex);
        MagicBookPageSpread spread = spreads[wrappedIndex];

        SetLeftPageContent(spread.LeftPagePrefab);
        SetRightPageContent(spread.RightPagePrefab);

        currentSpreadIndex = wrappedIndex;
    }

    /// <summary>
    /// Replaces the left page content.
    /// </summary>
    /// <param name="pagePrefab">The prefab to spawn on the left page.</param>
    private void SetLeftPageContent(GameObject pagePrefab)
    {
        DestroyContent(currentLeftPageContent);
        currentLeftPageContent = SpawnPageContent(pagePrefab, leftPageContentAnchor);
    }

    /// <summary>
    /// Replaces the right page content.
    /// </summary>
    /// <param name="pagePrefab">The prefab to spawn on the right page.</param>
    private void SetRightPageContent(GameObject pagePrefab)
    {
        DestroyContent(currentRightPageContent);
        currentRightPageContent = SpawnPageContent(pagePrefab, rightPageContentAnchor);
    }

    /// <summary>
    /// Checks whether the book is currently allowed to change spreads.
    /// </summary>
    /// <returns>True if spreads can be changed.</returns>
    private bool CanChangeSpread()
    {
        if (SpreadCount <= 1)
            return false;

        if (pageTurnView != null && pageTurnView.IsTurning)
            return false;

        if (bookController == null)
            return true;

        return bookController.IsOpen;
    }

    /// <summary>
    /// Instantiates one page content prefab under the given anchor.
    /// </summary>
    /// <param name="pagePrefab">The page content prefab to instantiate.</param>
    /// <param name="pageAnchor">The page anchor that receives the prefab.</param>
    /// <returns>The spawned page content object, or null if no prefab was assigned.</returns>
    private GameObject SpawnPageContent(GameObject pagePrefab, Transform pageAnchor)
    {
        if (pagePrefab == null || pageAnchor == null)
            return null;

        GameObject instance = Instantiate(pagePrefab, pageAnchor);
        Transform instanceTransform = instance.transform;

        instanceTransform.localPosition = pageContentLocalOffset;
        instanceTransform.localRotation = Quaternion.identity;
        instanceTransform.localScale = Vector3.one;

        return instance;
    }

    /// <summary>
    /// Destroys one spawned content object.
    /// </summary>
    /// <param name="contentObject">The content object to destroy.</param>
    private static void DestroyContent(GameObject contentObject)
    {
        if (contentObject == null)
            return;

        Destroy(contentObject);
    }

    /// <summary>
    /// Wraps an index into the valid spread index range.
    /// </summary>
    /// <param name="index">The raw spread index.</param>
    /// <returns>A valid wrapped spread index.</returns>
    private int WrapIndex(int index)
    {
        int count = SpreadCount;

        if (count <= 0)
            return 0;

        int wrapped = index % count;

        if (wrapped < 0)
            wrapped += count;

        return wrapped;
    }
}