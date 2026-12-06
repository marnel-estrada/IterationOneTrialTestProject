namespace Game {
    /// <summary>
    /// A world object that reacts to a tap. Found by CameraController's tap raycast.
    /// </summary>
    public interface ITappable {
        void Tap();
    }
}
