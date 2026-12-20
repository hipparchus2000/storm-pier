using System;
using UnityEngine;
namespace Stormpier {
  public class Health : MonoBehaviour {
    public float max = 100f; public float armour = 0f;
    public bool invulnerable; // subway tube / occupied vehicle (WebGL parity)
    public float Current { get; private set; }
    public bool Dead => Current <= 0f;
    public event Action<float,float> Changed;      // current, max
    public event Action<Health,string> Died;        // self, attacker name
    void Awake(){ Current = max; }
    public void ResetHealth(float hp=-1){ Current = hp<0?max:hp; Changed?.Invoke(Current,max); }
    public void TakeDamage(float dmg, string attacker=""){
      if(Dead||invulnerable) return;
      float absorbed = Mathf.Min(armour, dmg*0.6f); armour -= absorbed;
      Current -= (dmg-absorbed); Changed?.Invoke(Current,max);
      if(Dead) Died?.Invoke(this, attacker);
    }
    public void Heal(float n){ if(!Dead){ Current=Mathf.Min(max,Current+n); Changed?.Invoke(Current,max);} }
    public void AddArmour(float n){ armour=Mathf.Min(50f,armour+n); }
  }
}
