namespace PreviewBuild {
    // Ownership lasts through release so a duplicate input event cannot reach the native tool.
    public sealed class PreviewGesture {
        public bool OwnsRelease { get; private set; }
        public bool Pending { get; private set; }

        public void Reset() { OwnsRelease = Pending = false; }
        public void Start() { OwnsRelease = Pending = true; }
        public void Block() { OwnsRelease = true; Pending = false; }
        public void Cancel() { Pending = false; }

        public void Commit(System.Action place) {
            if (!Pending) return;
            Pending = false;
            place();
        }
    }
}
