using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The farmer can hide in the barn: right-click it with him picked and he runs to the doors and goes inside.
// Right-clicking the barn while he is in offers the barn's menu or taking him out; if the barn is knocked down he
// comes out on his own. With nobody inside, the barn's menu is the mutation menu.
/// <summary>
/// Research barn building that shelters and heals the farmer and opens the captured-alien research interface.
/// Add it to the barn prefab with a BarnHangar; context actions connect its shelter and research behavior to player interaction.
/// </summary>
[RequireComponent(typeof(BarnHangar))]
public class Barn : Buildable, IContextInteractable
{
    [Header("Shelter Healing")]
    [Tooltip("Health restored per second to the farmer while he is inside an intact barn.")]
    [SerializeField] private float healPerSecondInside = 15f;

    private Farmer heading; // on his way to the doors
    private Farmer inside;
    private float healAccumulator;

    [SerializeField] private static BarnResearchUIController barnResearchUIController;

    public bool HasFarmer => inside != null;
    public override bool CanBeRemoved => false;

    protected override void Awake()
    {
        maxHealth = GameConstants.Instance.BarnMaxHealth;
        base.Awake();
    }

    protected override void Reset()
    {
        base.Reset();
        maxHealth = GameConstants.Instance.BarnMaxHealth;
    }

    // The ground in front of the doors.
    public Vector3 Door
    {
        get
        {
            Vector3 threshold = GetComponent<BarnHangar>().ThresholdPosition;
            return NavMesh.SamplePosition(threshold, out NavMeshHit hit, 5f, NavMesh.AllAreas) ? hit.position : threshold;
        }
    }
    
    [Header("Barn Sounds")]
    [Tooltip("Sound played when the farmer enters the barn.")]
    [SerializeField] private SoundObject doorOpenSound;
    [Tooltip("Sound played when the farmer leaves the barn.")]
    [SerializeField] private SoundObject doorCloseSound;

    // He goes in once he reaches the doors, unless he is ordered somewhere else first.
    public void TakeIn(Farmer farmer)
    {
        heading = farmer;
    }

    private void Update()
    {
        if (inside != null && !Down && !inside.Down && inside.CurrentHealth < inside.CalculatedMaxHealth)
        {
            healAccumulator += healPerSecondInside * Time.deltaTime;
            int wholeHeal = Mathf.FloorToInt(healAccumulator);
            if (wholeHeal > 0)
            {
                healAccumulator -= wholeHeal;
                inside.HealAmount(wholeHeal);
            }
        }

        if (heading == null) return;
        var agent = heading.GetComponent<NavMeshAgent>();
        Vector3 door = Door;
        if (heading.Down || Down || Flat(agent.destination - door) > 1f)
        {
            heading = null;
            return;
        }
        if (Flat(heading.transform.position - door) > 1f) return;

        inside = heading;
        healAccumulator = 0f;
        heading = null;
        inside.gameObject.SetActive(false);

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(doorOpenSound, AudioSource);
        }
    }

    private void LetOut()
    {
        if (inside == null) return;
        inside.transform.position = Door;
        inside.gameObject.SetActive(true);
        inside = null;
        healAccumulator = 0f;
        
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(doorCloseSound, AudioSource);
        }
    }

    protected override void HandleDestroyed()
    {
        base.HandleDestroyed();
        LetOut();
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    private static void OpenMenu()
    {
        if (barnResearchUIController == null)
            barnResearchUIController = FindAnyObjectByType<BarnResearchUIController>(FindObjectsInactive.Include);

        if (barnResearchUIController != null)
        {
            barnResearchUIController.OpenMenu();
            TutorialManager.NotifyBarnOpened();
        }
        else
        {
            Debug.LogWarning("[Barn] BarnResearchUIController not found in scene!");
        }
    }

    #region IContextInteractable Implementation

    public IReadOnlyList<ContextActionData> GetContextActions()
    {
        if (!TutorialManager.CanInteractWithBarn)
            return System.Array.Empty<ContextActionData>();

        var actions = new List<ContextActionData>
        {
            new ContextActionData("Open Barn", OpenMenu)
        };

        // Only show the "Take Farmer Out" action if there's a farmer inside the barn
        if (HasFarmer)
        {
            actions.Add(new ContextActionData("Take Farmer Out", LetOut));
        }

        return actions;
    }

    #endregion
}
