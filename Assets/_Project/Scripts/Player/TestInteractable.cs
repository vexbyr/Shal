using UnityEngine;

namespace Shal
{
    // Только для Test_Role1: пишет в Console, что взаимодействие сработало.
    public class TestInteractable : Interactable
    {
        public override void Interact()
        {
            Debug.Log("Interact: " + name);
        }
    }
}
