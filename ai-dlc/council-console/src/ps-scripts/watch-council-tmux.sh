#!/bin/bash
# Watch Council Sessions with tmux
# Creates tmux session with panes to monitor Agent Teams sessions in real-time

set -e

TOPIC_SLUG=""
LOG_DIR="council-log"
BASE_PATH="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MAX_AGE_MINUTES=60

# Find project root (council-console/)
find_project_root() {
    local current="$BASE_PATH"
    while [ "$current" != "/" ]; do
        if [ -d "$current/council-models" ]; then
            echo "$current"
            return 0
        fi
        current="$(dirname "$current")"
    done
    return 1
}

# Get council log directories
get_council_log_dirs() {
    local root_path="$1"
    local log_dirs=()
    
    # Check root council-log
    if [ -d "$root_path/$LOG_DIR" ]; then
        while IFS= read -r dir; do
            [ -n "$dir" ] && log_dirs+=("$dir")
        done < <(find "$root_path/$LOG_DIR" -mindepth 1 -maxdepth 1 -type d 2>/dev/null)
    fi
    
    # Check council-models/*/council-log (legacy locations)
    if [ -d "$root_path/council-models" ]; then
        while IFS= read -r model_dir; do
            if [ -d "$model_dir/$LOG_DIR" ]; then
                while IFS= read -r dir; do
                    [ -n "$dir" ] && log_dirs+=("$dir")
                done < <(find "$model_dir/$LOG_DIR" -mindepth 1 -maxdepth 1 -type d 2>/dev/null)
            fi
        done < <(find "$root_path/council-models" -mindepth 1 -maxdepth 1 -type d 2>/dev/null)
    fi
    
    printf '%s\n' "${log_dirs[@]}"
}

# Read teammate names from a council.config.json file
read_agents_from_config() {
    local config_path="$1"
    local names=()
    if command -v jq &> /dev/null; then
        while IFS= read -r name; do
            [ -n "$name" ] && names+=("$name")
        done < <(jq -r '.agents.teammates[].name' "$config_path" 2>/dev/null)
    else
        while IFS= read -r name; do
            name=$(echo "$name" | sed 's/.*"name"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/')
            [ -n "$name" ] && names+=("$name")
        done < <(grep -o '"name"[[:space:]]*:[[:space:]]*"[^"]*"' "$config_path" 2>/dev/null | grep -v "promptFile")
    fi
    printf '%s\n' "${names[@]}"
}

# Get agents from config.
# $1 = root_path, $2 = session_path (optional).
# When session_path is inside council-models/{model}/council-log/... the
# function reads that model's config so that adversarial-debate,
# parallel-investigation, etc. return their own teammate list.
get_council_agents() {
    local root_path="$1"
    local session_path="$2"
    local agents=("Coordinator")
    local models_path="$root_path/council-models"
    local found=false

    # Strategy 1: match session path to its owning model directory
    if [ -n "$session_path" ] && [ -d "$models_path" ]; then
        case "$session_path" in
            "$models_path"/*)
                local relative="${session_path#$models_path/}"
                local model_name="${relative%%/*}"
                if [ -n "$model_name" ]; then
                    local config="$models_path/$model_name/council.config.json"
                    if [ ! -f "$config" ]; then
                        # Try one level deeper (e.g. stage-1-refinery)
                        for sub in "$models_path/$model_name"/*/; do
                            case "$session_path" in
                                "${sub}"*)
                                    local candidate="${sub}council.config.json"
                                    [ -f "$candidate" ] && config="$candidate"
                                    break
                                    ;;
                            esac
                        done
                    fi
                    if [ -f "$config" ]; then
                        while IFS= read -r name; do
                            [ -n "$name" ] && agents+=("$name")
                        done < <(read_agents_from_config "$config")
                        found=true
                    fi
                fi
                ;;
        esac
    fi

    # Strategy 2: scan all model configs and return the first found
    if [ "$found" = false ] && [ -d "$models_path" ]; then
        while IFS= read -r model_dir; do
            local config_path="$model_dir/council.config.json"
            if [ -f "$config_path" ]; then
                while IFS= read -r name; do
                    [ -n "$name" ] && agents+=("$name")
                done < <(read_agents_from_config "$config_path")
                found=true
                break
            fi
        done < <(find "$models_path" -mindepth 1 -maxdepth 1 -type d 2>/dev/null)
    fi

    # Fallback
    if [ ${#agents[@]} -eq 1 ]; then
        agents+=("Product Analyst" "Architect" "QA Strategist")
    fi
    
    printf '%s\n' "${agents[@]}"
}

# Normalize agent name for log file
get_log_filename() {
    local agent_name="$1"
    echo "$agent_name" | tr '[:upper:]' '[:lower:]' | tr -d ' ' | tr -d -c 'a-z0-9'
}

# Find most recent session
find_session() {
    local root_path="$1"
    local topic_slug="$2"
    
    if [ -n "$topic_slug" ]; then
        # Find specific session
        while IFS= read -r dir; do
            if [ "$(basename "$dir")" = "$topic_slug" ]; then
                echo "$dir"
                return 0
            fi
        done < <(get_council_log_dirs "$root_path")
    else
        # Find most recent session
        local most_recent=""
        local most_recent_time=0
        
        while IFS= read -r dir; do
            local mtime=$(stat -c %Y "$dir" 2>/dev/null || stat -f %m "$dir" 2>/dev/null || echo 0)
            if [ "$mtime" -gt "$most_recent_time" ]; then
                most_recent_time=$mtime
                most_recent="$dir"
            fi
        done < <(get_council_log_dirs "$root_path")
        
        [ -n "$most_recent" ] && echo "$most_recent"
    fi
}

# Main execution
usage() {
    cat << EOF
Usage: $0 [OPTIONS]

Options:
    -t, --topic-slug SLUG    Watch specific session by topic slug
    -l, --list               List available sessions
    -h, --help               Show this help message

Examples:
    $0                       # Watch most recent session
    $0 -t my-topic-slug      # Watch specific session
    $0 -l                    # List available sessions
EOF
}

LIST_ONLY=false

while [[ $# -gt 0 ]]; do
    case $1 in
        -t|--topic-slug)
            TOPIC_SLUG="$2"
            shift 2
            ;;
        -l|--list)
            LIST_ONLY=true
            shift
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            echo "Unknown option: $1" >&2
            usage
            exit 1
            ;;
    esac
done

PROJECT_ROOT=$(find_project_root)
if [ -z "$PROJECT_ROOT" ]; then
    echo "Error: Could not find council-console project root" >&2
    exit 1
fi

if [ "$LIST_ONLY" = true ]; then
    echo "Available council sessions:"
    echo ""
    while IFS= read -r dir; do
        if [ -n "$dir" ]; then
            slug=$(basename "$dir")
            mtime=$(stat -c %y "$dir" 2>/dev/null || stat -f %Sm "$dir" 2>/dev/null || echo "unknown")
            echo "  - $slug (modified: $mtime)"
        fi
    done < <(get_council_log_dirs "$PROJECT_ROOT")
    exit 0
fi

SESSION_PATH=$(find_session "$PROJECT_ROOT" "$TOPIC_SLUG")
if [ -z "$SESSION_PATH" ]; then
    echo "Error: No council session found" >&2
    echo ""
    echo "Available sessions:"
    while IFS= read -r dir; do
        [ -n "$dir" ] && echo "  - $(basename "$dir")"
    done < <(get_council_log_dirs "$PROJECT_ROOT")
    exit 1
fi

TOPIC_SLUG=$(basename "$SESSION_PATH")
AGENTS=($(get_council_agents "$PROJECT_ROOT" "$SESSION_PATH"))
LOGS_PATH="$SESSION_PATH/logs"

echo "Watching session: $TOPIC_SLUG"
echo "Agents: ${AGENTS[*]}"
echo ""

# Check if tmux is available
if ! command -v tmux &> /dev/null; then
    echo "Error: tmux is not installed" >&2
    echo "Install with: sudo apt-get install tmux  # Debian/Ubuntu" >&2
    echo "            brew install tmux            # macOS" >&2
    exit 1
fi

# Create tmux session
SESSION_NAME="council-$TOPIC_SLUG"

# Kill existing session if it exists
tmux kill-session -t "$SESSION_NAME" 2>/dev/null || true

# Create new session with first agent
FIRST_AGENT="${AGENTS[0]}"
FIRST_LOG="$LOGS_PATH/$(get_log_filename "$FIRST_AGENT").log"

if [ -f "$FIRST_LOG" ]; then
    tmux new-session -d -s "$SESSION_NAME" -n "$FIRST_AGENT" "tail -f '$FIRST_LOG'"
else
    tmux new-session -d -s "$SESSION_NAME" -n "$FIRST_AGENT" "echo 'Waiting for $FIRST_AGENT log...' && sleep 1 && tail -f '$FIRST_LOG' 2>/dev/null || watch -n 2 'ls -la \"$LOGS_PATH\"'"
fi

# Split panes for remaining agents
for i in $(seq 1 $((${#AGENTS[@]} - 1))); do
    AGENT="${AGENTS[$i]}"
    LOG_FILE="$LOGS_PATH/$(get_log_filename "$AGENT").log"
    
    # Split horizontally for first half, vertically for second half
    if [ $i -le $((${#AGENTS[@]} / 2)) ]; then
        tmux split-window -h -t "$SESSION_NAME"
    else
        tmux split-window -v -t "$SESSION_NAME"
    fi
    
    if [ -f "$LOG_FILE" ]; then
        tmux send-keys -t "$SESSION_NAME" "tail -f '$LOG_FILE'" C-m
    else
        tmux send-keys -t "$SESSION_NAME" "echo 'Waiting for $AGENT log...' && sleep 1 && tail -f '$LOG_FILE' 2>/dev/null || watch -n 2 'ls -la \"$LOGS_PATH\"'" C-m
    fi
    tmux rename-window -t "$SESSION_NAME" "$AGENT"
done

# Add status pane at the bottom
tmux split-window -v -t "$SESSION_NAME"
tmux send-keys -t "$SESSION_NAME" "while true; do clear; echo '=== Council Status ==='; echo ''; ROUNDS=\$(ls -1t \"$SESSION_PATH\"/round-*.md 2>/dev/null | head -5); if [ -n \"\$ROUNDS\" ]; then echo 'Rounds completed:'; echo \"\$ROUNDS\" | while read f; do echo \"  Round \$(basename \"\$f\" | sed 's/round-\\(.*\\)\\.md/\\1/') - \$(stat -c %y \"\$f\" 2>/dev/null || stat -f %Sm \"\$f\" 2>/dev/null)\"; done; else echo 'No rounds yet...'; fi; [ -f \"$SESSION_PATH/decision.md\" ] && echo '' && echo '✓ Decision reached!'; [ -f \"$SESSION_PATH/rejection.md\" ] && echo '' && echo '✗ Topic rejected'; [ -f \"$SESSION_PATH/escalation.md\" ] && echo '' && echo '⚠ Escalation'; sleep 2; done" C-m
tmux rename-window -t "$SESSION_NAME" "Status"

# Select layout
tmux select-layout -t "$SESSION_NAME" tiled

# Attach to session
echo "Tmux session '$SESSION_NAME' created. Attaching..."
echo "Press Ctrl+B then D to detach (session will continue running)"
echo ""
tmux attach-session -t "$SESSION_NAME"
