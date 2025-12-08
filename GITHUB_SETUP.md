# GitHub Setup Instructions

## Step 1: Create Repository on GitHub

1. Go to https://github.com/new
2. **Repository name**: BookStoreApp
3. **Visibility**: Private (recommended)
4. **DO NOT** check "Initialize this repository with"
5. Click **Create repository**

You'll see a page with setup instructions. Copy your repository URL.

---

## Step 2: Connect Local Repository to GitHub

Open PowerShell in your project directory and run:

```powershell
cd C:\Users\MahfuzulHoque\source\repos\BookStoreApp

# Replace YOUR_USERNAME with your actual GitHub username
git remote add origin https://github.com/YOUR_USERNAME/BookStoreApp.git

# Rename branch to main (if not already)
git branch -M main

# Push to GitHub for the first time
git push -u origin main
```

Example with actual username:
```powershell
git remote add origin https://github.com/johndoe/BookStoreApp.git
git branch -M main
git push -u origin main
```

---

## Step 3: Verify Push Successful

1. Go to your GitHub repository: `https://github.com/YOUR_USERNAME/BookStoreApp`
2. You should see all your files
3. Commit history visible under "Commits"

---

## Step 4: Future Development Workflow

### Create Feature Branch
```powershell
git checkout -b feature/order-entry-screen
```

### Make Changes & Commit
```powershell
# See what changed
git status

# Stage changes
git add .

# Or stage specific files
git add src\BookStoreApp.UI\Forms\OrderEntryForm.cs

# Commit with clear message
git commit -m "feat: implement order entry screen

- Add ISBN input with autocomplete
- Implement real-time profit calculation
- Add discount validation"

# Push to GitHub
git push origin feature/order-entry-screen
```

### Create Pull Request (Code Review)
1. Go to GitHub repository
2. You'll see "Compare & pull request" button
3. Click it
4. Add description of changes
5. Click "Create pull request"
6. Review changes, then "Merge pull request"

---

## Useful Git Commands

```powershell
# See current branches
git branch -a

# Switch to existing branch
git checkout develop

# Create and switch to new branch
git checkout -b feature/new-feature

# See your changes
git status
git diff
git diff src\MyFile.cs

# See commit history
git log
git log --oneline

# Undo changes before committing
git restore src\MyFile.cs

# Undo last commit (keep changes)
git reset --soft HEAD~1

# See what will be pushed
git log origin/main..main

# Pull latest from GitHub
git pull origin main
```

---

## Branch Strategy (Recommended)

```
main (production-ready)
  ↑
develop (integration branch)
  ↑
  ├── feature/order-entry-screen
  ├── feature/reporting
  ├── feature/sync-service
  └── bugfix/profit-calculation
```

Workflow:
1. Create feature branch from `develop`
2. Make changes and commit
3. Push to GitHub
4. Create Pull Request
5. After code review, merge to `develop`
6. When ready to release, merge `develop` to `main`

---

## Troubleshooting

### "fatal: remote origin already exists"
```powershell
# Remove existing remote and re-add
git remote remove origin
git remote add origin https://github.com/YOUR_USERNAME/BookStoreApp.git
git push -u origin main
```

### "Permission denied (publickey)"
You need SSH key setup:
```powershell
# Generate SSH key
ssh-keygen -t ed25519 -C "your-email@example.com"

# Add to GitHub:
# Settings → SSH and GPG keys → New SSH key
# Paste your public key from ~/.ssh/id_ed25519.pub

# Then use SSH URL instead:
git remote set-url origin git@github.com:YOUR_USERNAME/BookStoreApp.git
```

### "fatal: 'origin' does not appear to be a 'git' repository"
```powershell
# Make sure you're in the right directory
cd C:\Users\MahfuzulHoque\source\repos\BookStoreApp

# Check remote
git remote -v

# If empty, re-add
git remote add origin https://github.com/YOUR_USERNAME/BookStoreApp.git
```

---

## Tips for Success

1. **Commit early, commit often** - Small focused commits are easier to review
2. **Write clear commit messages** - Future you will understand what changed
3. **Push to GitHub daily** - Don't lose work if your machine crashes
4. **Review your changes before committing** - `git diff` catches mistakes
5. **Keep branches short-lived** - Merge within 1-2 days to avoid conflicts

---

## Example Workflow Session

```powershell
# 1. Start new feature
cd C:\Users\MahfuzulHoque\source\repos\BookStoreApp
git pull origin develop
git checkout -b feature/order-entry-screen

# 2. Make changes
# ... edit OrderEntryForm.cs ...

# 3. Verify changes
git status
git diff src\BookStoreApp.UI\Forms\OrderEntryForm.cs

# 4. Stage and commit
git add src\BookStoreApp.UI\Forms\
git commit -m "feat(ui): implement order entry screen with profit validation"

# 5. Push to GitHub
git push origin feature/order-entry-screen

# 6. Create Pull Request on GitHub
# Go to https://github.com/YOUR_USERNAME/BookStoreApp
# Click "Create pull request"
# Wait for review...

# 7. Merge when approved
# Click "Merge pull request" on GitHub

# 8. Delete feature branch
git checkout develop
git pull origin develop
git branch -d feature/order-entry-screen
git push origin --delete feature/order-entry-screen
```

---

## Your Repository is Ready! 🎉

After following Step 2 above, your code is safely on GitHub!

Next: Start building the order entry screen as detailed in `ROADMAP.md`.

Happy coding! 🚀
