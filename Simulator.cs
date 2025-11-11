using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaseInCSharp
{
    internal class Simulator
    {
        Game game;
        Random generator;
        List<GameSettings> test_cases;
        List<DerivedStats> reports;
        List<GameStats> sub_reports;

        GameStats current_report;
        Utils.LongCounter sims_counter;
        int repetitions;
        double winrate_min;
        double winrate_max;
        int ten_percent;
        double dead_end_margin;

        public void Simulate()
        {
            int testcase_index = 0;
            foreach (GameSettings test_case in test_cases)
            {
                game.settings = test_case;

                int thresholds_to_test = game.settings.room_corridor_length * (game.settings.max_rooms - 1);
                sub_reports = new List<GameStats>(thresholds_to_test);
                current_report.Reset();
                
                for (int skip_hide_threshold = 0; skip_hide_threshold < thresholds_to_test; skip_hide_threshold++)
                {
                    game.settings.prey_skip_hide_threshold = skip_hide_threshold;
                    for (int i = 0; i < repetitions; i++)
                    {
                        WinCondition win_condition = WinCondition.NONE;
                        game.Init();

                        // Take turns until someone wins.
                        while (win_condition == WinCondition.NONE)
                        {
                            win_condition = game.Turn();
                        }

                        sims_counter.counter++;

                        // If 10% of the repetitions have been completed...
                        if (i == ten_percent)
                        {
                            long predator_wins = current_report.predator_wins_vs_running + current_report.predator_wins_vs_hiding;
                            long games = current_report.predator_wins_vs_running + current_report.predator_wins_vs_hiding + current_report.prey_wins;
                            double winrate = Utils.Percentage(current_report.prey_wins, games);

                            // If the winrate is too high or too low with these settings, abort early.
                            if (winrate <= dead_end_margin || winrate >= 100 - dead_end_margin)
                            {
                                break;
                            }
                        }

                        game.Submit(ref current_report);
                    }

                    sub_reports.Add(current_report);
                }

                // Test to see if the result was desirable and if so, store it.
                GameStats best_report = sub_reports[Game.Get_Best_Result(sub_reports)];
                double current_winrate = best_report.Get_Prey_Winrate();

                if (current_winrate > winrate_min && current_winrate < winrate_max )
                {
                    reports.Add(new(sub_reports[Game.Get_Best_Result(sub_reports)], game.settings));
                }

                testcase_index++;
            }
        }

        public Simulator(ref List<GameSettings> _test_cases, ref List<DerivedStats> _reports, ref Utils.LongCounter _sims_counter, int _repetitions, double _winrate_min, double _winrate_max, double _dead_end_margin = 10)
        {
            test_cases = _test_cases;
            reports = _reports;
            sims_counter = _sims_counter;
            repetitions = _repetitions;
            dead_end_margin = _dead_end_margin;
            winrate_min = _winrate_min;
            winrate_max = _winrate_max;

            generator = new Random(Guid.NewGuid().GetHashCode());
            game = new(_test_cases[0], generator);
            ten_percent = repetitions / 10;
            current_report = new();
            sub_reports = new List<GameStats>(128);
        }
    }
}
