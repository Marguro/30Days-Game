using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using UnityEngine;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// Draws the customers in the shop. It makes one picture per customer in CustomerQueue and places it from the
    /// customer's stage and the time spent in it: walking in from the entrance to a shelf, standing at the shelf,
    /// walking out. It never changes the queue, so pausing, saving and loading need nothing special here.
    /// </summary>
    public class ShopFloor : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private ShelvesView shelves;
        [Tooltip("An inactive customer picture. Every customer is a copy of it.")]
        [SerializeField] private CustomerAgent template;
        [Tooltip("Where customers appear and disappear, outside the screen.")]
        [SerializeField] private Transform entrance;
        [Tooltip("The height customers stand at in front of the shelves.")]
        [SerializeField] private float standHeight = -3f;
        [Tooltip("How far from the middle of its shelf a customer may stand, so several can share one.")]
        [SerializeField, Min(0f)] private float standSpread = 0.45f;
        [SerializeField, Min(0f)] private float depthSpread = 0.12f;
        [Tooltip("Sorting order of the first customer. It should be above the shelves and the counter.")]
        [SerializeField] private int firstSortingOrder = 10;

        private readonly Dictionary<int, CustomerAgent> agents = new Dictionary<int, CustomerAgent>();
        private readonly List<int> gone = new List<int>();

        private GameSession shown;

        private void Awake() => template.gameObject.SetActive(false);

        private void LateUpdate()
        {
            GameSession session = game.State == GameState.Playing ? game.Session : null;
            // Another run was loaded: its customers get new pictures, even if their numbers match.
            if (session != shown)
            {
                RemoveAll();
                shown = session;
            }

            if (session == null)
                return;

            IReadOnlyList<ShopCustomer> customers = session.Customers.InShop;
            List<ShelfUnit> spots = new List<ShelfUnit>(shelves.VisibleUnits);

            foreach (ShopCustomer customer in customers)
            {
                if (!agents.TryGetValue(customer.id, out CustomerAgent agent))
                    agent = Create(customer);

                Place(agent, customer, spots, session);
            }

            RemoveGone(customers);
        }

        private CustomerAgent Create(ShopCustomer customer)
        {
            CustomerAgent agent = Instantiate(template, transform);
            agent.gameObject.name = "Customer " + customer.id;
            agent.gameObject.SetActive(true);
            agent.Id = customer.id;

            // The same id always gives the same look and place, so a loaded run looks like the one that was saved.
            var look = new System.Random(customer.id * 7919);
            Color tint = Color.HSVToRGB((float)look.NextDouble(), 0.25f, 1f);
            agent.SetLook(tint, firstSortingOrder + customer.id % 20);
            agents.Add(customer.id, agent);
            return agent;
        }

        private void Place(CustomerAgent agent, ShopCustomer customer, List<ShelfUnit> spots, GameSession session)
        {
            Vector3 door = entrance.position;
            Vector3 stand = StandingPlace(customer, spots);
            GameConfig config = session.Config;

            switch (customer.stage)
            {
                case CustomerStage.Entering:
                    agent.transform.position = Vector3.Lerp(door, stand, Progress(customer.stageTime, config.customerWalkInSeconds));
                    agent.SetFacing(false);
                    agent.ShowWanted(customer.request.wants, customer.request.quantity);
                    break;

                case CustomerStage.Browsing:
                    agent.transform.position = stand;
                    agent.ShowWanted(customer.request.wants, customer.request.quantity);
                    break;

                case CustomerStage.Leaving:
                    agent.transform.position = Vector3.Lerp(stand, door, Progress(customer.stageTime, config.customerWalkOutSeconds));
                    agent.SetFacing(true);
                    if (customer.bought)
                        agent.ShowTaken(config.FindProduct(customer.productId), customer.boughtQuantity);
                    else
                        agent.ShowNothing();
                    break;
            }
        }

        private Vector3 StandingPlace(ShopCustomer customer, List<ShelfUnit> spots)
        {
            if (spots.Count == 0)
                return new Vector3(entrance.position.x, standHeight, 0f);

            var look = new System.Random(customer.id * 104729);
            ShelfUnit shelf = spots[look.Next(spots.Count)];
            float sideways = ((float)look.NextDouble() * 2f - 1f) * standSpread;
            float depth = ((float)look.NextDouble() * 2f - 1f) * depthSpread;
            return new Vector3(shelf.transform.position.x + sideways, standHeight + depth, 0f);
        }

        private static float Progress(float time, float duration) => Mathf.Clamp01(time / Mathf.Max(0.01f, duration));

        private void RemoveGone(IReadOnlyList<ShopCustomer> customers)
        {
            gone.Clear();
            foreach (int id in agents.Keys)
            {
                bool present = false;
                foreach (ShopCustomer customer in customers)
                    if (customer.id == id)
                        present = true;

                if (!present)
                    gone.Add(id);
            }

            foreach (int id in gone)
            {
                Destroy(agents[id].gameObject);
                agents.Remove(id);
            }
        }

        private void RemoveAll()
        {
            foreach (CustomerAgent agent in agents.Values)
                Destroy(agent.gameObject);

            agents.Clear();
        }
    }
}
