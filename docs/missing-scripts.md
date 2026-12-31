# Diagnosing missing Unity scripts

1. Open the Console and fix compilation errors first. A script can appear missing while its assembly fails to compile.
2. Check that the file name matches the MonoBehaviour class name and that the script is in the expected assembly.
3. Check Git history for the script and its matching .meta file. Unity uses the GUID in the .meta file to resolve references.
4. If the original files exist in a known good commit, back up current work before restoring the matching pair from that commit.
5. Reopen the prefab in Prefab Mode and verify the component reference. Test the affected scene after imports finish.

Avoid deleting missing components before checking their serialized settings. Reattaching a script can lose the original field values.
