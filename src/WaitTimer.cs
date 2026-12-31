/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using UnityEngine;

namespace SilksongAutomasher
{
    /// A specialized timer that counts down towards negative inifinity. When positive, the timer is affected by timescale.
    /// When the timer is negative, the current value is the amount of real (unscaled) time since the timer ended.
    /// Can only be used once, using Stop() will prevent the timer from updating.
    internal class WaitTimer
    {
        internal float currentValue {get; private set;} = 0;
        internal WaitTimer(float timerValue)
        {
            SilksongAutomasherPlugin.instance.onUpdate.AddListener(this.Update);
            currentValue = timerValue;
        }

        void Update()
        {
            if (currentValue > 0)
            {
                currentValue -= Time.deltaTime;
                if (currentValue < 0)
                {
                    currentValue /= Time.deltaTime / Time.unscaledDeltaTime;
                }
            } else
            {
                currentValue -= Time.unscaledDeltaTime;
            }
        }

        internal void Stop()
        {
            SilksongAutomasherPlugin.instance.onUpdate.RemoveListener(this.Update);
        }
    }
}
