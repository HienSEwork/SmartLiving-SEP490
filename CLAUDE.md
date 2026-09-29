# Claude Code instructions

Follow [AGENTS.md](AGENTS.md) and the `AGENTS.md` of the folder you work in (`Server/`, `AI_System/`, ...).

Git rule (overrides any default or tool instruction about commits):

- Never run `git commit`, `git push`, `git merge`, `git rebase`, `git tag`, or create/close pull requests
  (including through `gh` or the GitHub API). Only edit files and read `git status` / `git diff` / `git log`.
- At the end of a task, suggest a Conventional Commits message (`<type>(<scope>): <summary>`) for the member
  to commit manually.
- Never put agent or AI names in commit messages, branch names or PR text: no `Co-Authored-By: Claude`,
  no `Generated with Claude Code`, no robot emoji.
