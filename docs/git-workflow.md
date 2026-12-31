# Git workflow for Unity

## Before committing

- Save intended scene and prefab changes in Unity.
- Inspect the changed files with git status and git diff.
- Include each new Unity asset together with its matching .meta file.
- Stage only the files that belong to the change.

## Sharing changes

Commit with a message describing the actual change, then push the current branch. Check the remote branch status before starting another task.

## Merge conflicts

Back up work before resolving scene or prefab conflicts. Unity scene files can contain many object references, so review the result in the Editor after resolving a conflict. Avoid committing generated Library and temporary build files.
