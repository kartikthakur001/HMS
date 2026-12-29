#!/usr/bin/env bash
# Checks a deployed API: the new build is the one answering, its dependencies work, records survive the cache, and
# sign-in is routed. Usage: check-deploy.sh <app url> <expected commit>. ATTEMPTS and WAIT_SECONDS can be overridden.
set -euo pipefail

app_url="${1:?app url}"
app_url="${app_url%/}"
expected_commit="${2:?expected commit}"
attempts="${ATTEMPTS:-12}"
wait_seconds="${WAIT_SECONDS:-15}"

answer="$(mktemp)"
trap 'rm -f "$answer"' EXIT

fail() {
  echo "::error title=API deploy check failed::$1"
  exit 1
}

# The old build can keep answering for a while after a deploy, so a healthy answer counts only from this commit.
healthy=false
problem=""
for attempt in $(seq 1 "$attempts"); do
  : > "$answer"
  status=$(curl -s -o "$answer" -w '%{http_code}' --max-time 60 "$app_url/health/deploy" || true)
  commit=$(jq -r '.version // empty' "$answer" 2>/dev/null || true)
  echo "Attempt $attempt: HTTP $status, build ${commit:-unknown}: $(head -c 500 "$answer")"

  if [[ "$commit" = "$expected_commit" ]] && [[ "$status" = "200" ]]; then
    healthy=true
    break
  elif [[ "$commit" = "$expected_commit" ]]; then
    problem="The new build is running but unhealthy. The attempts above name the failing check; its error is in the app's Log stream."
  elif [[ "$status" = "403" ]]; then
    problem="HTTP 403: the Free tier's daily CPU quota is probably used up."
  else
    problem="Build $expected_commit never answered (last: HTTP $status, build ${commit:-unknown}). Check the app's Log stream."
  fi

  if [[ "$attempt" -lt "$attempts" ]]; then sleep "$wait_seconds"; fi
done
[[ "$healthy" = true ]] || fail "$problem"

# An empty sign-in must be refused, which shows that controllers and validation are wired up.
status=$(curl -s -o /dev/null -w '%{http_code}' --max-time 60 -X POST \
  -H 'Content-Type: application/json' -d '{}' "$app_url/Auth/ValidateUserAsync" || true)
echo "Sign-in: HTTP $status"
case "$status" in
  400 | 401) echo "Deploy of $expected_commit is healthy." ;;
  *) fail "POST /Auth/ValidateUserAsync answered HTTP $status, expected 400 or 401." ;;
esac
