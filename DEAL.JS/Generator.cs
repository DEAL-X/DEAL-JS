using MiMFa.Engine.Model;

namespace MiMFa.Engine.DEAL.JS
{
    /// <summary>
    /// DEAL-specific JavaScript generator.
    /// Named and mixed arguments are normalized by the Assembler, so this
    /// stage deliberately leaves generated JavaScript untouched.
    /// </summary>
    public class Generator : MiMFa.Engine.JavaScript.Generator
    {
        public new Engine Engine { get; set; }

        public override bool Initialize(MiMFa.Engine.Engine engine)
        {
            if (engine != null) base.Initialize(Engine = engine as Engine);
            return true;
        }
    }
}
