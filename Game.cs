using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace ChaseInCSharp
{
    enum WinCondition { NONE, SURVIVED, CAUGHT_RUNNING, CAUGHT_HIDING }

    internal struct GameSettings
    {
        // Generic Settings (Iterate through these.)
        public int
            room_corridor_length,
            max_rooms,
            hiding_spot_amount;

        // Predator Settings (Iterate through these.)
        public int
            predator_die_size_movement,
            predator_die_quantity_movement;

        // Prey Settings (Iterate through these.)
        public int
            prey_die_size_movement,
            prey_die_quantity_movement,
            prey_die_size_scrounge,
            prey_skip_hide_threshold,
            prey_starting_items,
            prey_head_start,
            prey_stun_power;

        public GameSettings(int _room_corridor_length, int _max_rooms, int _hiding_spot_amount, int _predator_die_size_movement,
            int _predator_die_quantity_movement, int _prey_die_size_movement, int _prey_die_quantity_movement, int _prey_die_size_scrounge,
            int _prey_starting_items, int _prey_head_start, int _prey_stun_power)
        {
            room_corridor_length = _room_corridor_length;
            max_rooms = _max_rooms;
            hiding_spot_amount = _hiding_spot_amount;
            predator_die_size_movement = _predator_die_size_movement;
            predator_die_quantity_movement = _predator_die_quantity_movement;
            prey_die_size_movement = _prey_die_size_movement;
            prey_die_quantity_movement = _prey_die_quantity_movement;
            prey_die_size_scrounge = _prey_die_size_scrounge;
            prey_starting_items = _prey_starting_items;
            prey_head_start = _prey_head_start;
            prey_stun_power = _prey_stun_power;
            prey_skip_hide_threshold = 0;
        }
    }

    internal struct GameStats
    {
        // Predator Stats
        public long
            predator_wins_vs_running,
            predator_wins_vs_hiding,
            predator_turns,
            predator_steps_moved,
            attack_successes,
            attack_failures;

        // Prey Stats
        public long
            prey_wins,
            prey_turns,
            prey_steps_moved,
            rooms_visited,
            items_collected,
            hide_successes,
            hide_failures,
            close_calls;

        public double Get_Prey_Winrate()
        {
            long total_games = prey_wins + predator_wins_vs_hiding + predator_wins_vs_running;
            return Utils.Percentage(prey_wins, total_games);
        }

        public void Merge(GameStats _stats)
        {
            predator_wins_vs_running += _stats.predator_wins_vs_running;
            predator_wins_vs_hiding += _stats.predator_wins_vs_hiding;
            predator_turns += _stats.predator_turns;
            predator_steps_moved += _stats.predator_steps_moved;
            attack_successes += _stats.attack_successes;
            attack_failures += _stats.attack_failures;

            prey_wins += _stats.prey_wins;
            prey_turns += _stats.prey_turns;
            prey_steps_moved += _stats.prey_steps_moved;
            rooms_visited += _stats.rooms_visited;
            items_collected += _stats.items_collected;
            hide_successes += _stats.hide_successes;
            hide_failures += _stats.hide_failures;
            close_calls += _stats.close_calls;
        }

        public void Reset()
        {
            predator_wins_vs_running = 0;
            predator_wins_vs_hiding = 0;
            predator_turns = 0;
            predator_steps_moved = 0;
            attack_successes = 0;
            attack_failures = 0;

            prey_wins = 0;
            prey_turns = 0;
            prey_steps_moved = 0;
            rooms_visited = 0;
            items_collected = 0;
            hide_successes = 0;
            hide_failures = 0;
            close_calls = 0;
        }
    }
    
    internal struct DerivedStats
    {
        public GameSettings settings;

        // Predator Stats.
        public double
            predator_winrate,
            mean_predator_steps_moved,
            mean_attacks,
            mean_attack_successes,
            mean_attack_failures,

            prey_winrate,
            mean_prey_steps_moved,
            mean_rooms_visited,
            mean_items_collected,
            mean_hide_attempts,
            mean_hide_successes,
            mean_hide_failures,
            mean_close_calls;

            /*median_predator_steps_moved,
            median_attacks,
            median_attack_successes,
            median_attack_failures,

            median_prey_steps_moved,
            median_rooms_visited,
            median_items_collected,
            median_hide_attempts,
            median_hide_successes,
            median_hide_failures,
            median_close_calls;*/

        public DerivedStats(GameStats _stats, GameSettings _settings)
        {
            settings = _settings;
            GameStats stats = _stats;

            long predator_wins = stats.predator_wins_vs_running + stats.predator_wins_vs_hiding;
            long games = predator_wins + stats.prey_wins;

            predator_winrate = Utils.Percentage(predator_wins, games);
            mean_predator_steps_moved = Utils.Mean(stats.predator_steps_moved, games);
            mean_attacks = Utils.Mean((stats.attack_successes + stats.attack_failures), games);
            mean_attack_successes = Utils.Mean(stats.attack_successes, games);
            mean_attack_failures = Utils.Mean(stats.attack_failures, games);

            prey_winrate = Utils.Percentage(stats.prey_wins, games);
            mean_prey_steps_moved = Utils.Mean(stats.prey_steps_moved, games);
            mean_rooms_visited = Utils.Mean(stats.rooms_visited, games);
            mean_items_collected = Utils.Mean(stats.items_collected, games);
            mean_hide_attempts = Utils.Mean((stats.hide_successes + stats.hide_failures), games);
            mean_hide_successes = Utils.Mean(stats.hide_successes, games);
            mean_hide_failures = Utils.Mean(stats.hide_failures, games);
            mean_close_calls = Utils.Mean(stats.close_calls, games);
        }
    }

    internal class Game
    {
        public GameSettings settings;
        public Random dice;
        public WinCondition win_condition;

        // Predator State (Reset every rep.)
        public int
            predator_steps_moved,
            predator_stun;

        // Prey State (Reset every rep.)
        public int
            prey_steps_moved,
            prey_steps_since_last_room,
            prey_rooms_visited,
            prey_items_held,
            prey_hiding_spot;
        public bool
            prey_is_hiding;

        // Predator Stats (Reset every rep.)
        public int
            predator_turns,
            attack_successes,
            attack_failures;

        // Prey Stats (Reset every rep.)
        public int
            prey_turns,
            items_collected,
            hide_successes,
            hide_failures,
            close_calls;


        // Methods.
        public void Submit(ref GameStats stats)
        {
            stats.predator_turns += predator_turns;
            stats.predator_steps_moved += predator_steps_moved;
            stats.attack_successes += attack_successes;
            stats.attack_failures += attack_failures;

            stats.prey_turns += prey_turns;
            stats.prey_steps_moved += prey_steps_moved;
            stats.rooms_visited += prey_rooms_visited;
            stats.items_collected += items_collected;
            stats.hide_successes += hide_successes;
            stats.hide_failures += hide_failures;
            stats.close_calls += close_calls;

            switch (win_condition)
            {
                case WinCondition.SURVIVED:
                    stats.prey_wins++;
                    break;
                case WinCondition.CAUGHT_RUNNING:
                    stats.predator_wins_vs_running++;
                    break;
                case WinCondition.CAUGHT_HIDING:
                    stats.predator_wins_vs_hiding++;
                    break;
                default:
                    Console.WriteLine("ERROR: Invalid Win Condition in Game.Submit()");
                    Environment.Exit(1);
                    break;
            }
        }

        public static int Get_Best_Result(List<GameStats> list)
        {
            int best_index = 0;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].prey_wins >= list[best_index].prey_wins)
                {
                    best_index = i;
                }
            }
            return best_index;
        }

        public static void Prune_Results(ref List<DerivedStats> list, double winrate_min, double winrate_max)
        {
            List<DerivedStats> new_list = new();

            foreach (DerivedStats result in list)
            {
                if (result.prey_winrate >= winrate_min && result.prey_winrate <= winrate_max)
                {
                    new_list.Add(result);
                }
            }

        }

        public void Init()
        {
            win_condition = WinCondition.NONE;

            predator_turns = 0;
            predator_steps_moved = 0;
            predator_stun = settings.prey_head_start;

            prey_turns = 0;
            prey_steps_moved = 0;
            prey_steps_since_last_room = 0;
            prey_rooms_visited = 0;
            prey_items_held = settings.prey_starting_items;
            prey_is_hiding = false;

            attack_successes = 0;
            attack_failures = 0;

            items_collected = 0;
            hide_successes = 0;
            hide_failures = 0;
            close_calls = 0;
        }

        public int Roll_Dice(int die_size, int die_quantity = 1)
        {
            int total = 0;

            for (int i = 0; i < die_quantity; i++)
            {
                total += dice.Next(die_size) + 1;
            }
            return total;
        }

        public WinCondition Turn()
        {
            bool debugging = false;
            if (prey_turns >= 10000)
            {
                debugging = true;
            }
            if (prey_turns > 10040)
            {
                Environment.Exit(1);
            }

            // Prey always goes first.
            // Movement.

            prey_turns++;

            int initial_position = prey_steps_moved;

            int movement = Roll_Dice(settings.prey_die_quantity_movement, settings.prey_die_size_movement);

            // If the prey is hiding, they cannot move, so nullify pending movement.
            movement *= prey_is_hiding ? 0 : 1;

            // Apply pending movement.
            prey_steps_moved += movement;
            prey_steps_since_last_room += movement;
            int traversed = prey_steps_moved - initial_position;
            int distance_to_predator = prey_steps_moved - predator_steps_moved;

            if (debugging) { Console.WriteLine($"\nPrey Turn Start:\nPrey rolls {movement} on movement.  Prey hiding: {prey_is_hiding}.\nTraversed: {traversed}."); }

            // Check if the player has reached a new room.
            if (prey_steps_since_last_room >= settings.room_corridor_length && !prey_is_hiding)
            {
                prey_rooms_visited++;
                prey_steps_since_last_room = prey_steps_moved % settings.room_corridor_length;

                // If they have, check to see if they win.
                if (prey_rooms_visited >= settings.max_rooms)
                {
                    win_condition = WinCondition.SURVIVED;
                    return win_condition;
                }

                if (Roll_Dice(settings.prey_die_size_scrounge) == settings.prey_die_size_scrounge)
                {
                    prey_items_held++;
                    items_collected++;
                }

                if (distance_to_predator < settings.prey_skip_hide_threshold)
                {
                    prey_is_hiding = true;
                    prey_hiding_spot = Roll_Dice(settings.hiding_spot_amount);
                }
            }
            

            // Predator always goes second.
            // Stun.
            predator_turns++;

            if (predator_stun > 0)
            {
                predator_stun--;
                return win_condition;
            }

            // Movement.
            movement = Roll_Dice(settings.predator_die_size_movement, settings.predator_die_quantity_movement);
            int close_call_die = (settings.predator_die_size_movement * settings.predator_die_quantity_movement) / 4;
            if (distance_to_predator - movement <= close_call_die && distance_to_predator - movement > 0)
            {
                close_calls++;
            }

            // Apply pending movement.
            predator_steps_moved += movement;
            distance_to_predator = prey_steps_moved - predator_steps_moved;

            if (distance_to_predator <= 0)
            {
                predator_steps_moved = prey_steps_moved;

                if (!prey_is_hiding)
                {
                    if (prey_items_held > 0)
                    {
                        predator_stun += settings.prey_stun_power;
                        prey_items_held--;
                        attack_failures++;
                        close_calls++;
                    }
                    else
                    {
                        win_condition = WinCondition.CAUGHT_RUNNING;
                        attack_successes++;
                    }
                }
                else
                {
                    int search_target = Roll_Dice(settings.hiding_spot_amount);

                    if (search_target == prey_hiding_spot) {
                        if (prey_items_held > 0)
                        {
                            predator_stun += settings.prey_stun_power;
                            prey_items_held--;
                            attack_failures++;
                            hide_failures++;
                            prey_is_hiding = false;
                            close_calls++;
                        }
                        else
                        {
                            attack_successes++;
                            hide_failures++;
                            win_condition = WinCondition.CAUGHT_HIDING;
                        }
                    }
                    else
                    {
                        predator_stun += settings.prey_stun_power;
                        hide_successes++;
                        prey_is_hiding = false;
                        close_calls++;
                    }
                }
            }

            return win_condition;
        }

        // Constructor.
        public Game(GameSettings s, Random rg)
        {
            dice = rg;
            settings = s;
        }
    }
}