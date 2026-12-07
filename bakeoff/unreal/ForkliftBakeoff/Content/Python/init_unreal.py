import os
if os.environ.get("BAKEOFF_RUN") == "1":
    import bakeoff_build  # runs main() on import
