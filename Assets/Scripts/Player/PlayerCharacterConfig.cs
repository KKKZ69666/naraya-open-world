using System;

namespace Naraya.Player
{
    [Serializable]
    public class PlayerCharacterConfig
    {
        public string DisplayName = "Raka";
        public int Age = 21;
        public float HeightCm = 175f;
        public float WeightKg = 63f;
        public string Origin = "Naraya";
        public string Backstory = "A young man who tries to build a better life in the city, while facing its harsh reality.";

        public float WalkSpeed = 3.2f;
        public float RunSpeed = 6.2f;
        public float SprintSpeed = 9.0f;
        public float CrouchSpeed = 2.0f;
        public float JumpHeight = 1.35f;
        public float Gravity = -22f;
        public float TurnSmoothSpeed = 12f;
    }
}
