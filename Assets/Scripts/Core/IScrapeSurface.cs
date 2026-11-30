using UnityEngine;

namespace Layers.Core
{
    /// <summary>
    /// Something the scraper can damage. Lets the scraper and the wall work together
    /// without either knowing the other's concrete type.
    /// </summary>
    public interface IScrapeSurface
    {
        /// <summary>
        /// Scrapes along the path from <paramref name="from"/> to <paramref name="to"/> (world space)
        /// with a round head of <paramref name="radius"/>, dealing <paramref name="damagePerUnit"/>
        /// HP per world unit travelled to everything under the head.
        /// </summary>
        void Scrape(Vector2 from, Vector2 to, float radius, float damagePerUnit);
    }
}
