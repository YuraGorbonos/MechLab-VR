using System.Collections.Generic;
using System.Linq;
using SkillForge.Core;

namespace SkillForge.WorkContexts
{
    public class CarWorkContext : IWorkContext
    {
        private readonly Dictionary<string, PartState> _parts = new();

        public void ApplyAction(Intention intent)
        {
            switch (intent.action)
            {
                case "loosen":
                    _parts[intent.targetObject] = PartState.Loosened;
                    break;

                case "remove":
                    _parts[intent.targetObject] = PartState.Removed;
                    break;

                case "install":
                    _parts[intent.targetObject] = PartState.Installed;
                    break;

                case "tighten":
                    _parts[intent.targetObject] = PartState.Default;
                    break;
            }
        }

        public string[] GetRemovedTargetIds()
        {
            return _parts.Where(part => part.Value == PartState.Removed).Select(part => part.Key).ToArray();
        }

        public void ResetState()
        {
            _parts.Clear();
        }
    }
}