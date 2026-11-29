namespace D_Dev.DamageableSystem
{
    public interface IDamageEffect
    {
        void Apply(DamageData damageData, DamageContext context);
    }
}
