using UnityEngine;
using CodeBase.StaticData;
using CodeBase.StaticData.Ability;

namespace CodeBase.Ability
{
    public abstract class AbilityBase : IAbility
    {
        public string AbilityName { get; protected set; }
        public Sprite Icon { get; protected set; }
        public float Cooldown { get; protected set; }
        public float RemainingCooldown { get; protected set; }
        public bool IsReady => RemainingCooldown <= 0f;

        protected readonly Transform playerTransform;
        protected readonly Rigidbody2D playerRb;
        
        protected AbilityBase(
            Transform playerTransform,
            Rigidbody2D playerRb,
            AbilityStaticData staticData)
        {
            this.playerTransform = playerTransform;
            this.playerRb = playerRb;
            AbilityName = staticData.menuName;
            Icon = staticData.abilityIcon; // NEW
            Cooldown = staticData.abilityCooldown;
            RemainingCooldown = 0f;
        }

        public void Execute()
        {
            if (!IsReady) return;
            
            OnExecute();
            RemainingCooldown = Cooldown;
        }

        public void ReduceCooldown(float seconds) =>
            RemainingCooldown = Mathf.Max(0f, RemainingCooldown - seconds);

        public void Tick(float deltaTime)
        {
            if (RemainingCooldown > 0f)
                RemainingCooldown -= deltaTime;
                
            OnTick(deltaTime);
        }

        protected abstract void OnExecute();
        protected virtual void OnTick(float deltaTime) { }
    }
}