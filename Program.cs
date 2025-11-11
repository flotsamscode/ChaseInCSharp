using System.Threading;
using Windows.Devices.HumanInterfaceDevice;

namespace ChaseInCSharp
{
    internal class Program
    {
        internal struct ThreadData
        {
            public List<GameSettings> test_cases;
            public List<DerivedStats> reports;
            public Utils.LongCounter sim_counter;

            public ThreadData(int test_case_size, int reports_size)
            {
                test_cases = new(test_case_size);
                reports = new(reports_size);
                sim_counter = new();
            }
        }

        static void Main(string[] args)
        {
            var watch_total = System.Diagnostics.Stopwatch.StartNew();

            int repetitions = int.Parse(args[0]);
            double min_wr_target = double.Parse(args[1]);
            double max_wr_target = double.Parse(args[2]);

            int n_threads = 15;
            int reps_per_thread = repetitions / n_threads + 1;
            double dead_end_margin = 4.0;

            // Test constraints

            int[]
                con_room_corridor_length = { 10, 15, 20, 25, 30 },
                con_max_rooms = { 3, 4, 5, 6 },
                con_hiding_spot_amount = { 2, 3, 4 };

            int[]
                con_predator_die_size_movement = { 4, 6, 8, 10, 12, 16, 20 },
                con_predator_die_quantity_movement = { 1, 2 };

            int[]
                con_prey_die_size_movement = { 4, 6, 8, 10, 12, 16, 20 },
                con_prey_die_quantity_movement = { 1, 2 },
                con_prey_die_size_scrounge = { 4, 6, 8, 10, 12, 16, 20 },
                con_prey_starting_items = { 0, 1 },
                con_prey_head_start = { 0, 1, 2 },
                con_prey_stun_power = { 1, 2 };

            // Should be around 1.382 million.
            long combinations =
                con_room_corridor_length.Length *
                con_max_rooms.Length *
                con_hiding_spot_amount.Length *
                con_predator_die_size_movement.Length *
                con_predator_die_quantity_movement.Length *
                con_prey_die_size_movement.Length *
                con_prey_die_quantity_movement.Length *
                con_prey_die_size_scrounge.Length *
                con_prey_starting_items.Length *
                con_prey_head_start.Length *
                con_prey_stun_power.Length;


            // Build the data structures which will hold items for the threads to use.
            int combinations_per_thread = (int)Math.Ceiling(combinations / (double)n_threads);
            List<Task> tasks = new (n_threads);

            ThreadData[] thread_data = new ThreadData[n_threads];

            for (int i = 0; i < n_threads; i++)
            {
                thread_data[i] = new ThreadData(combinations_per_thread, combinations_per_thread);
            }


            // Build the test cases.
            int current_thread = 0;

            var watch_build_testcases = System.Diagnostics.Stopwatch.StartNew();

            foreach (int room_corridor_length in con_room_corridor_length)
            {
                foreach (int max_rooms in con_max_rooms)
                {
                    foreach (int hiding_spot_amount in con_hiding_spot_amount)
                    {
                        foreach (int predator_die_size_movement in con_predator_die_size_movement)
                        {
                            foreach (int predator_die_quantity_movement in con_predator_die_quantity_movement)
                            {
                                foreach (int prey_die_size_movement in con_prey_die_size_movement)
                                {
                                    foreach (int prey_die_quantity_movement in con_prey_die_quantity_movement)
                                    {
                                        foreach (int prey_die_size_scrounge in con_prey_die_size_scrounge)
                                        {
                                            foreach (int prey_starting_items in con_prey_starting_items)
                                            {
                                                foreach (int prey_head_start in con_prey_head_start)
                                                {
                                                    foreach (int prey_stun_power in con_prey_stun_power)
                                                    {
                                                        // Deal the test cases out to each thread like cards at a poker game.
                                                        // Should ensure that we never go out of bounds.

                                                        GameSettings new_test_case = new GameSettings(
                                                            room_corridor_length,
                                                            max_rooms,
                                                            hiding_spot_amount,
                                                            predator_die_size_movement,
                                                            predator_die_quantity_movement,
                                                            prey_die_size_movement,
                                                            prey_die_quantity_movement,
                                                            prey_die_size_scrounge,
                                                            prey_starting_items,
                                                            prey_head_start,
                                                            prey_stun_power
                                                            );

                                                        thread_data[current_thread].test_cases.Add(new_test_case);

                                                        current_thread++;

                                                        if (current_thread >= n_threads)
                                                        {
                                                            current_thread = 0;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            watch_build_testcases.Stop();

            for (int i = 0; i < n_threads; i++)
            {
                Simulator new_simulator = new(ref thread_data[i].test_cases, ref thread_data[i].reports, ref thread_data[i].sim_counter, repetitions, min_wr_target, max_wr_target);
                Task new_task = Task.Run(() => { new_simulator.Simulate(); });
                tasks.Add(new_task);
            }


            var watch_simulations = System.Diagnostics.Stopwatch.StartNew();
            Task.WaitAll(tasks.ToArray());
            watch_simulations.Stop();

            // Create a string array with the lines of text

            List<string> lines = new();

            long simulations_completed = 0;
            long total_number_of_reports = 0;

            foreach (ThreadData data in thread_data)
            {
                total_number_of_reports += data.reports.Count;
                simulations_completed += data.sim_counter.counter;

                foreach (DerivedStats report in data.reports)
                {
                    lines.Add($"{report.prey_winrate},{report.predator_winrate},{report.mean_prey_steps_moved},{report.mean_rooms_visited}" +
                        $",{report.mean_items_collected},{report.mean_hide_attempts},{report.mean_hide_successes},{report.mean_hide_failures}" +
                        $",{report.mean_close_calls},{report.mean_predator_steps_moved},{report.mean_attacks},{report.mean_attack_successes}" +
                        $",{report.mean_attack_failures}" +
                        $",{report.settings.room_corridor_length},{report.settings.max_rooms},{report.settings.hiding_spot_amount}" +
                        $",{report.settings.predator_die_size_movement},{report.settings.predator_die_quantity_movement}" +
                        $",{report.settings.prey_die_size_movement},{report.settings.prey_die_quantity_movement},{report.settings.prey_die_size_scrounge}" +
                        $",{report.settings.prey_skip_hide_threshold},{report.settings.prey_starting_items},{report.settings.prey_head_start},{report.settings.prey_stun_power}");
                }
            }

            


            // Set a variable to the Documents path.
            string docPath = ".\\";

            // Write the string array to a new file named "WriteLines.txt".
            using (StreamWriter outputFile = new StreamWriter(Path.Combine(docPath, "chase_test_results.csv")))
            {
                outputFile.WriteLine("Prey Winrate,Predator Winrate,Avg. Prey Steps Moved,Avg. Rooms Visited,Avg. Items Collected,Avg. Hide Attempts" +
                    ",Avg. Hide Successes,Avg. Hide Failures,Avg. Close Calls,Avg. Predator Steps Moved,Avg. Attacks,Avg. Attack Successes" +
                    ",Avg. Attack Failures,Room Corridor Length,Max Rooms,Hiding Spot Amount,Predator Die Size Movement,Predator Die Quantity Movement" +
                    ",Prey Die Size Movement,Prey Die Quantity Movement,Prey Die Size Scrounge,Prey Skip Hide Threshold,Prey Starting Items,Prey Head Start" +
                    ",Prey Stun Power");
                foreach (string line in lines)
                    outputFile.WriteLine(line);
            }

            watch_total.Stop();
            Console.WriteLine($"Took {watch_total.ElapsedMilliseconds / (double)1000} seconds to complete the whole thing.");
            Console.WriteLine($"Took {watch_build_testcases.ElapsedMilliseconds / (double)1000} seconds to complete the building of test cases.");
            Console.WriteLine($"Took {watch_simulations.ElapsedMilliseconds / (double)1000} seconds to complete just the simulations.");
            Console.WriteLine($"Number of simulations run: {simulations_completed:n0}\n");
        }
    }
}
