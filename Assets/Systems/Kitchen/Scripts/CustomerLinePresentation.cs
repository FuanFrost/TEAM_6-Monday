using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookingGame
{
    /// <summary>Reusable line prefab with five authored queue anchors, spawn and exit.</summary>
    public sealed class CustomerLinePresentation : MonoBehaviour
    {
        [Tooltip("Draw each distinct prefab once before refilling the random pool. Duplicate entries are ignored. Each prefab owns its sprite list and no-repeat appearance pool.")]
        public CustomerPresentation[] customerPrefabs = Array.Empty<CustomerPresentation>();
        public Transform[] queueAnchors = Array.Empty<Transform>();
        public Transform spawnAnchor;
        public Transform exitAnchor;
        [Tooltip("0 for the original window, 1 for the opposite-side window.")]
        [Range(0, 1)] public int serviceLane;
        public GameObject barkPanel;
        public TMPro.TMP_Text barkLabel;
        private readonly Dictionary<string, CustomerPresentation> views = new Dictionary<string, CustomerPresentation>();
        private readonly Dictionary<CustomerPresentation, CustomerPresentation.AppearancePool> appearancePools = new Dictionary<CustomerPresentation, CustomerPresentation.AppearancePool>();
        private bool initialized;
        private System.Random appearanceRandom;
        private readonly List<CustomerPresentation> remainingPrefabs = new List<CustomerPresentation>();
        private CustomerPresentation previousPrefab;
        private string displayedBark;

        public void ValidateConfiguration()
        {
            if (queueAnchors.Length != 5 || spawnAnchor == null || exitAnchor == null)
                throw new InvalidOperationException("Customer Line needs five queue anchors, a Spawn anchor and an Exit anchor.");
            if (customerPrefabs == null || customerPrefabs.Length == 0)
                throw new InvalidOperationException("Customer Line needs at least one prefab in Customer Prefabs.");
            var unique = new HashSet<Transform>();
            foreach (var anchor in queueAnchors)
                if (anchor == null || !unique.Add(anchor)) throw new InvalidOperationException("Customer Line queue anchors must be assigned and distinct.");
            foreach (var prefab in customerPrefabs)
            {
                if (prefab == null)
                    throw new InvalidOperationException("Customer Line contains an unassigned Customer Prefabs entry.");
                prefab.ValidateConfiguration();
            }
        }

        public void ResetPresentation()
        {
            foreach (var view in views.Values)
                if (view != null) { view.gameObject.SetActive(false); Destroy(view.gameObject); }
            views.Clear();
            initialized = false;
            appearanceRandom = null;
            remainingPrefabs.Clear();
            appearancePools.Clear();
            previousPrefab = null;
            displayedBark = null;
            if (barkPanel != null) barkPanel.SetActive(false);
        }

        private CustomerPresentation DrawCustomerPrefab()
        {
            if (remainingPrefabs.Count == 0)
                foreach (var prefab in customerPrefabs)
                    if (!remainingPrefabs.Contains(prefab)) remainingPrefabs.Add(prefab);

            // Normally the previous prefab has already been removed. At a pool boundary,
            // skip it for the first draw when another choice exists to avoid back-to-back repeats.
            int excluded = remainingPrefabs.Count > 1 ? remainingPrefabs.IndexOf(previousPrefab) : -1;
            int index = appearanceRandom.Next(remainingPrefabs.Count - (excluded >= 0 ? 1 : 0));
            if (excluded >= 0 && index >= excluded) index++;
            var selected = remainingPrefabs[index];
            remainingPrefabs.RemoveAt(index);
            previousPrefab = selected;
            return selected;
        }

        public void Present(KitchenRoundHost host, float deltaTime)
        {
            var snapshot = host.Round.Snapshot;
            if (appearanceRandom == null) appearanceRandom = new System.Random(host.seed + serviceLane);
            var live = new HashSet<string>();
            var arrivals = new List<string>();
            var departures = new List<string>();
            bool useBarkPanel = barkPanel != null && barkLabel != null;
            string newBark = null;
            bool newBarkIsDeparting = false;
            foreach (var customer in snapshot.CustomersAt(serviceLane))
            {
                live.Add(customer.CustomerId);
                if (!views.TryGetValue(customer.CustomerId, out var view))
                {
                    var prefab = DrawCustomerPrefab();
                    if (!appearancePools.TryGetValue(prefab, out var appearancePool))
                    {
                        appearancePool = prefab.CreateAppearancePool(appearanceRandom);
                        appearancePools.Add(prefab, appearancePool);
                    }
                    view = Instantiate(prefab, transform);
                    appearancePool.ApplyTo(view);
                    view.name = customer.CustomerId;
                    view.transform.position = !initialized && !customer.IsDeparting
                        ? queueAnchors[customer.QueuePosition].position : spawnAnchor.position;
                    views.Add(customer.CustomerId, view);
                }
                Vector3 destination = customer.IsDeparting ? exitAnchor.position : queueAnchors[customer.QueuePosition].position;
                bool arrived = view.Present(customer, snapshot.OrderAt(serviceLane), destination, host, deltaTime, !useBarkPanel);
                // If two customers speak in this pass, let the departure reaction take precedence.
                if (useBarkPanel && !string.IsNullOrEmpty(view.NewBark) && (!newBarkIsDeparting || customer.IsDeparting))
                {
                    newBark = view.NewBark;
                    newBarkIsDeparting = customer.IsDeparting;
                }
                if (deltaTime > 0f && arrived)
                {
                    if (customer.IsDeparting) departures.Add(customer.CustomerId);
                    else if (!customer.Arrived) arrivals.Add(customer.CustomerId);
                }
            }
            if (useBarkPanel)
            {
                if (newBark != null) displayedBark = newBark;
                bool show = displayedBark != null && snapshot.Phase == RoundPhase.Playing;
                if (show && barkLabel.text != displayedBark) barkLabel.text = displayedBark;
                if (barkPanel.activeSelf != show) barkPanel.SetActive(show);
            }
            initialized = true;
            var removed = new List<string>();
            foreach (var pair in views)
                if (!live.Contains(pair.Key))
                {
                    pair.Value.gameObject.SetActive(false);
                    Destroy(pair.Value.gameObject);
                    removed.Add(pair.Key);
                }
            foreach (string id in removed) views.Remove(id);
            // Dispatch after iterating the immutable snapshot, never recursively during a round command.
            foreach (string id in departures) host.Round.CustomerDeparted(id);
            foreach (string id in arrivals) host.Round.CustomerArrived(id);
        }
    }
}
