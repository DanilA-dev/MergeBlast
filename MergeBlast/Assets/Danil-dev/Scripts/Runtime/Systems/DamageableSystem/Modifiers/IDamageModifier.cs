namespace D_Dev.DamageableSystem
{
    public interface IDamageModifier
    {
        void Modify(ref DamageData damageData, DamageContext context);
    }
}
