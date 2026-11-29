using D_Dev.PolymorphicValueSystem.Compare;

namespace D_Dev.Entity.Extensions
{
    public class EntityInfoValueCompare : BasePolymorphicValueCompare<EntityInfo>
    {
        #region Public

        public override bool Compare(EntityInfo value, EntityInfo valueTo) => value == valueTo;

        #endregion
    }
}
