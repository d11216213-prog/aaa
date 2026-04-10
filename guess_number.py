import json
import os
import random
import time
from datetime import datetime

SCORES_FILE = "scores.json"
TOP_N = 10
MISSING_SCORE_PENALTY = 10**9


def load_scores():
    if not os.path.exists(SCORES_FILE):
        return []
    try:
        with open(SCORES_FILE, "r", encoding="utf-8") as f:
            data = json.load(f)
        if isinstance(data, list):
            return data
    except (json.JSONDecodeError, IOError):
        pass
    return []


def save_scores(scores):
    with open(SCORES_FILE, "w", encoding="utf-8") as f:
        json.dump(scores, f, ensure_ascii=False, indent=2)


def format_seconds(sec):
    sec = float(sec)
    if sec < 60:
        return f"{sec:.2f}s"
    m = int(sec // 60)
    s = sec - (m * 60)
    return f"{m}m {s:.2f}s"


def score_sort_key(s):
    return (s.get("tries", MISSING_SCORE_PENALTY), s.get("time_seconds", MISSING_SCORE_PENALTY))


def best_record(scores, player):
    player_scores = [s for s in scores if s.get("player") == player]
    if not player_scores:
        return None
    # 先比 tries，再比 time_seconds
    player_scores.sort(key=score_sort_key)
    return player_scores[0]


def print_leaderboard(scores, top_n=TOP_N):
    if not scores:
        print("\n目前沒有任何紀錄。\n")
        return

    ranked = sorted(scores, key=score_sort_key)[:top_n]

    print(f"\n=== 排行榜 Top {min(top_n, len(ranked))}（猜中次數少優先，次要比時間）===\n")
    print(f"{'Rank':<5}{'Player':<16}{'Tries':<8}{'Time':<10}{'When'}")
    print("-" * 60)
    for i, r in enumerate(ranked, 1):
        when = r.get("when", "")
        print(f"{i:<5}{r.get('player',''):<16}{r.get('tries',0):<8}{format_seconds(r.get('time_seconds',0)):<10}{when}")
    print()


def play_one_round(player):
    target = random.randint(1, 100)
    tries = 0
    start = time.time()

    print("\n我已經想好 1~100 的一個數字。開始猜吧！")

    while True:
        s = input("請輸入你的猜測（1~100）：").strip()

        if not s.isdigit():
            print("請輸入整數。")
            continue

        guess = int(s)
        if not (1 <= guess <= 100):
            print("請輸入 1~100 之間的數字。")
            continue

        tries += 1

        if guess < target:
            print("太小了！")
        elif guess > target:
            print("太大了！")
        else:
            elapsed = time.time() - start
            print(f"恭喜 {player} 猜中了！答案是 {target}。")
            print(f"本局：{tries} 次，耗時 {format_seconds(elapsed)}")
            return tries, elapsed


def main():
    print("猜數字遊戲（1~100）")
    scores = load_scores()

    player = input("請輸入玩家名稱：").strip() or "Player"

    # 先顯示玩家最佳紀錄（如果有）
    br = best_record(scores, player)
    if br:
        print(f"\n你的最佳紀錄：{br['tries']} 次，耗時 {format_seconds(br['time_seconds'])}（{br.get('when','')}）")
    else:
        print("\n你目前還沒有最佳紀錄，來創下第一筆吧！")

    # 先看排行榜（可選）
    show = input("要先看排行榜嗎？(y/n)：").strip().lower()
    if show == "y":
        print_leaderboard(scores)

    while True:
        tries, elapsed = play_one_round(player)

        record = {
            "player": player,
            "tries": tries,
            "time_seconds": elapsed,
            "when": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
        }
        scores.append(record)
        save_scores(scores)

        # 更新並顯示玩家最佳紀錄
        new_br = best_record(scores, player)
        if new_br:
            print(f"\n你的最佳紀錄：{new_br['tries']} 次，耗時 {format_seconds(new_br['time_seconds'])}（{new_br.get('when','')}）")

        # 顯示排行榜（可選）
        show = input("要看排行榜嗎？(y/n)：").strip().lower()
        if show == "y":
            print_leaderboard(scores)

        again = input("要再玩一局嗎？(y/n)：").strip().lower()
        if again != "y":
            print("遊戲結束，下次再玩！")
            break


if __name__ == "__main__":
    main()
