using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Economy : SiiNBlockCore
    {
        #region variables
        internal string bank { get; set; } = "";
        internal string player { get; set; } = "";

        internal List<string> companies { get; set; } = new List<string>();
        internal List<string> garages { get; set; } = new List<string>();
        internal List<string> garage_ignore_list { get; set; } = new List<string>();

        internal string game_progress { get; set; } = "";
        internal string event_queue { get; set; } = "";
        internal string mail_ctrl { get; set; } = "";
        internal string oversize_offer_ctrl { get; set; } = "";

        internal SaveNumber game_time { get; set; } = 0;

        internal SCS_Float game_time_secs { get; set; } = 0;

        internal SaveNumber game_time_initial { get; set; } = 0;
        internal SaveNumber achievements_added { get; set; } = 0;

        internal bool new_game { get; set; } = false;

        internal SaveNumber total_distance { get; set; } = 0;
        internal SaveNumber experience_points { get; set; } = 0;

        internal SaveNumber adr { get; set; } = 0;
        internal SaveNumber long_dist { get; set; } = 0;
        internal SaveNumber heavy { get; set; } = 0;
        internal SaveNumber fragile { get; set; } = 0;
        internal SaveNumber urgent { get; set; } = 0;
        internal SaveNumber mechanical { get; set; } = 0;

        internal SaveNumber[] _playerSkills { get; set; } = new SaveNumber[6] { 0, 0, 0, 0, 0, 0 };

        internal List<SCS_Color> user_colors = new List<SCS_Color>();

        internal string delivery_log { get; set; } = "";
        internal string ferry_log { get; set; } = "";
        internal string police_offence_log { get; set; } = "";

        internal SaveNumber stored_camera_mode { get; set; } = 0;
        internal SaveNumber stored_actor_state { get; set; } = 0;
        internal SaveNumber stored_high_beam_style { get; set; } = 0;

        internal SCS_Float_2 stored_actor_windows_state { get; set; } = new SCS_Float_2();

        internal SaveNumber stored_actor_wiper_mode { get; set; } = 0;
        internal SaveNumber stored_actor_retarder { get; set; } = 0;
        internal SaveNumber stored_display_mode { get; set; } = 0;

        internal SaveNumber stored_display_mode_on_dashboard { get; set; } = 0;
        internal SaveNumber stored_display_mode_on_gps { get; set; } = 0;

        internal SaveNumber stored_dashboard_map_mode { get; set; } = 0;
        internal SaveNumber stored_world_map_zoom { get; set; } = 0;
        internal SaveNumber stored_online_job_id { get; set; } = 0;

        internal List<string> stored_online_gps_behind { get; set; } = new List<string>();
        internal List<string> stored_online_gps_ahead { get; set; } = new List<string>();
        internal List<string> stored_online_gps_behind_waypoints { get; set; } = new List<string>();
        internal List<string> stored_online_gps_ahead_waypoints { get; set; } = new List<string>();
        internal List<string> stored_online_gps_avoid_waypoints { get; set; } = new List<string>();

        internal string stored_special_job { get; set; } = "";

        internal string police_ctrl { get; set; } = "";

        internal SaveNumber stored_map_state { get; set; } = 0;
        internal SaveNumber stored_gas_pump_money { get; set; } = 0;

        internal SCS_Float stored_weather_change_timer { get; set; } = 0;

        internal SaveNumber stored_current_weather { get; set; } = 0;

        internal SCS_Float stored_rain_wetness { get; set; } = 0;

        internal SaveNumber time_zone { get; set; } = 0;

        internal string time_zone_name { get; set; } = "";

        internal Vector_3i last_ferry_position { get; set; } = new Vector_3i();

        internal bool stored_show_weigh { get; set; } = false;
        internal bool stored_need_to_weigh { get; set; } = false;

        internal Vector_3i stored_nav_start_pos { get; set; } = new Vector_3i();
        internal Vector_3i stored_nav_end_pos { get; set; } = new Vector_3i();

        internal List<string> stored_gps_behind { get; set; } = new List<string>();
        internal List<string> stored_gps_ahead { get; set; } = new List<string>();
        internal List<string> stored_gps_behind_waypoints { get; set; } = new List<string>();
        internal List<string> stored_gps_ahead_waypoints { get; set; } = new List<string>();
        internal List<string> stored_gps_avoid_waypoints { get; set; } = new List<string>();

        internal Vector_3i stored_start_tollgate_pos { get; set; } = new Vector_3i();

        internal SaveNumber stored_tutorial_state { get; set; } = 0;

        internal List<string> stored_map_actions { get; set; } = new List<string>();

        internal SaveNumber clean_distance_counter { get; set; } = 0;
        internal SaveNumber clean_distance_max { get; set; } = 0;
        internal SaveNumber no_cargo_damage_distance_counter { get; set; } = 0;
        internal SaveNumber no_cargo_damage_distance_max { get; set; } = 0;
        internal SaveNumber no_violation_distance_counter { get; set; } = 0;
        internal SaveNumber no_violation_distance_max { get; set; } = 0;
        internal SaveNumber total_real_time { get; set; } = 0;

        internal SCS_Float real_time_seconds { get; set; } = 0;

        internal List<string> visited_cities { get; set; } = new List<string>();
        internal List<SaveNumber> visited_cities_count { get; set; } = new List<SaveNumber>();

        internal string last_visited_city { get; set; } = "";

        internal List<SaveNumber> discovered_cutscene_items { get; set; } = new List<SaveNumber>();
        internal List<SaveNumber> discovered_cutscene_items_states { get; set; } = new List<SaveNumber>();

        internal List<string> unlocked_dealers { get; set; } = new List<string>();
        internal List<string> unlocked_recruitments { get; set; } = new List<string>();

        internal SaveNumber total_screeshot_count { get; set; } = 0;
        internal SaveNumber undamaged_cargo_row { get; set; } = 0;
        internal SaveNumber service_visit_count { get; set; } = 0;

        internal SCS_Float_3 last_service_pos { get; set; } = new SCS_Float_3();

        internal SaveNumber gas_station_visit_count { get; set; } = 0;

        internal SCS_Float_3 last_gas_station_pos { get; set; } = new SCS_Float_3();

        internal SaveNumber emergency_call_count { get; set; } = 0;
        internal SaveNumber ai_crash_count { get; set; } = 0;
        internal SaveNumber truck_color_change_count { get; set; } = 0;
        internal SaveNumber red_light_fine_count { get; set; } = 0;
        internal SaveNumber cancelled_job_count { get; set; } = 0;
        internal SaveNumber total_fuel_litres { get; set; } = 0;
        internal SaveNumber total_fuel_price { get; set; } = 0;

        internal List<string> transported_cargo_types { get; set; } = new List<string>();

        internal SaveNumber achieved_feats { get; set; } = 0;
        internal SaveNumber discovered_roads { get; set; } = 0;

        internal List<SaveNumber> discovered_items { get; set; } = new List<SaveNumber>();

        internal List<string> drivers_offer { get; set; } = new List<string>();

        internal string freelance_truck_offer { get; set; } = "";

        internal SaveNumber trucks_bought_online { get; set; } = 0;
        internal SaveNumber special_cargo_timer { get; set; } = 0;

        internal List<string> screen_access_list { get; set; } = new List<string>();
        internal List<string> driver_pool { get; set; } = new List<string>();

        internal string registry { get; set; } = "";

        internal bool company_jobs_invitation_sent { get; set; } = false;

        internal SaveNumber company_check_hash { get; set; } = 0;

        internal List<SaveNumber> relations { get; set; } = new List<SaveNumber>();

        internal List<string> bus_stops { get; set; } = new List<string>();

        internal string bus_job_log { get; set; } = "";

        internal SaveNumber bus_experience_points { get; set; } = 0;
        internal SaveNumber bus_total_distance { get; set; } = 0;
        internal SaveNumber bus_finished_job_count { get; set; } = 0;
        internal SaveNumber bus_cancelled_job_count { get; set; } = 0;
        internal SaveNumber bus_total_passengers { get; set; } = 0;
        internal SaveNumber bus_total_stops { get; set; } = 0;
        internal SaveNumber bus_game_time { get; set; } = 0;
        internal SaveNumber bus_playing_time { get; set; } = 0;

        //v1.49

        internal string used_vehicle_assortment { get; set; } = "";

        //v1.49

        #endregion

        internal Economy()
        { }

        internal Economy(string[] _input)
        {
            string tagLine = "", dataLine = "";

            foreach (string currentLine in _input)
            {
                if (currentLine.Contains(':'))
                {
                    string[] splittedLine = currentLine.Split(new char[] { ':' }, 2);

                    tagLine = splittedLine[0].Trim();
                    dataLine = splittedLine[1].Trim();
                }
                else
                {
                    tagLine = currentLine.Trim();
                    dataLine = "";
                }

                try
                {
                    switch (tagLine)
                    {
                        case "":
                        case "economy":
                        case "}":
                            {
                                break;
                            }

                        case "bank":
                            {
                                bank = dataLine;
                                break;
                            }

                        case "player":
                            {
                                player = dataLine;
                                break;
                            }

                        case "companies":
                            {
                                companies.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("companies["):
                            {
                                companies.Add(dataLine);
                                break;
                            }

                        case "garages":
                            {
                                garages.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("garages["):
                            {
                                garages.Add(dataLine);
                                break;
                            }

                        case "garage_ignore_list":
                            {
                                garage_ignore_list.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("garage_ignore_list["):
                            {
                                garage_ignore_list.Add(dataLine);
                                break;
                            }

                        case "game_progress":
                            {
                                game_progress = dataLine;
                                break;
                            }

                        case "event_queue":
                            {
                                event_queue = dataLine;
                                break;
                            }

                        case "mail_ctrl":
                            {
                                mail_ctrl = dataLine;
                                break;
                            }

                        case "oversize_offer_ctrl":
                            {
                                oversize_offer_ctrl = dataLine;
                                break;
                            }

                        case "game_time":
                            {
                                game_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "game_time_secs":
                            {
                                game_time_secs = dataLine;
                                break;
                            }

                        case "game_time_initial":
                            {
                                // nil, sentinel values and arbitrarily large integers are all kept verbatim.
                                game_time_initial = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "achievements_added":
                            {
                                achievements_added = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "new_game":
                            {
                                new_game = bool.Parse(dataLine);
                                break;
                            }

                        case "total_distance":
                            {
                                total_distance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "experience_points":
                            {
                                experience_points = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "adr":
                            {
                                adr = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "long_dist":
                            {
                                long_dist = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "heavy":
                            {
                                heavy = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "fragile":
                            {
                                fragile = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "urgent":
                            {
                                urgent = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "mechanical":
                            {
                                mechanical = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "user_colors":
                            {
                                user_colors.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("user_colors["):
                            {
                                user_colors.Add(new SCS_Color(dataLine));
                                break;
                            }

                        case "delivery_log":
                            {
                                delivery_log = dataLine;
                                break;
                            }

                        case "ferry_log":
                            {
                                ferry_log = dataLine;
                                break;
                            }

                        case "police_offence_log":
                            {
                                police_offence_log = dataLine;
                                break;
                            }

                        case "stored_camera_mode":
                            {
                                stored_camera_mode = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_actor_state":
                            {
                                stored_actor_state = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_high_beam_style":
                            {
                                stored_high_beam_style = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_actor_windows_state":
                            {
                                stored_actor_windows_state = new SCS_Float_2(dataLine);
                                break;
                            }

                        case "stored_actor_wiper_mode":
                            {
                                stored_actor_wiper_mode = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_actor_retarder":
                            {
                                stored_actor_retarder = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_display_mode":
                            {
                                stored_display_mode = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_display_mode_on_dashboard":
                            {
                                stored_display_mode_on_dashboard = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_display_mode_on_gps":
                            {
                                stored_display_mode_on_gps = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_dashboard_map_mode":
                            {
                                stored_dashboard_map_mode = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_world_map_zoom":
                            {
                                stored_world_map_zoom = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_online_job_id":
                            {
                                stored_online_job_id = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_online_gps_behind":
                            {
                                stored_online_gps_behind.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_online_gps_behind["):
                            {
                                stored_online_gps_behind.Add(dataLine);
                                break;
                            }

                        case "stored_online_gps_ahead":
                            {
                                stored_online_gps_ahead.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_online_gps_ahead["):
                            {
                                stored_online_gps_ahead.Add(dataLine);
                                break;
                            }

                        case "stored_online_gps_behind_waypoints":
                            {
                                stored_online_gps_behind_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_online_gps_behind_waypoints["):
                            {
                                stored_online_gps_behind_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_online_gps_ahead_waypoints":
                            {
                                stored_online_gps_ahead_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_online_gps_ahead_waypoints["):
                            {
                                stored_online_gps_ahead_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_online_gps_avoid_waypoints":
                            {
                                stored_online_gps_avoid_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_online_gps_avoid_waypoints["):
                            {
                                stored_online_gps_avoid_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_special_job":
                            {
                                stored_special_job = dataLine;
                                break;
                            }

                        case "police_ctrl":
                            {
                                police_ctrl = dataLine;
                                break;
                            }

                        case "stored_map_state":
                            {
                                stored_map_state = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_gas_pump_money":
                            {
                                stored_gas_pump_money = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_weather_change_timer":
                            {
                                stored_weather_change_timer = dataLine;
                                break;
                            }

                        case "stored_current_weather":
                            {
                                stored_current_weather = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_rain_wetness":
                            {
                                stored_rain_wetness = dataLine;
                                break;
                            }

                        case "time_zone":
                            {
                                time_zone = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "time_zone_name":
                            {
                                time_zone_name = dataLine;
                                break;
                            }

                        case "last_ferry_position":
                            {
                                last_ferry_position = new Vector_3i(dataLine);
                                break;
                            }

                        case "stored_show_weigh":
                            {
                                stored_show_weigh = bool.Parse(dataLine);
                                break;
                            }

                        case "stored_need_to_weigh":
                            {
                                stored_need_to_weigh = bool.Parse(dataLine);
                                break;
                            }

                        case "stored_nav_start_pos":
                            {
                                stored_nav_start_pos = new Vector_3i(dataLine);
                                break;
                            }

                        case "stored_nav_end_pos":
                            {
                                stored_nav_end_pos = new Vector_3i(dataLine);
                                break;
                            }

                        case "stored_gps_behind":
                            {
                                stored_gps_behind.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_gps_behind["):
                            {
                                stored_gps_behind.Add(dataLine);
                                break;
                            }

                        case "stored_gps_ahead":
                            {
                                stored_gps_ahead.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_gps_ahead["):
                            {
                                stored_gps_ahead.Add(dataLine);
                                break;
                            }

                        case "stored_gps_behind_waypoints":
                            {
                                stored_gps_behind_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_gps_behind_waypoints["):
                            {
                                stored_gps_behind_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_gps_ahead_waypoints":
                            {
                                stored_gps_ahead_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_gps_ahead_waypoints["):
                            {
                                stored_gps_ahead_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_gps_avoid_waypoints":
                            {
                                stored_gps_avoid_waypoints.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_gps_avoid_waypoints["):
                            {
                                stored_gps_avoid_waypoints.Add(dataLine);
                                break;
                            }

                        case "stored_start_tollgate_pos":
                            {
                                stored_start_tollgate_pos = new Vector_3i(dataLine);
                                break;
                            }                            

                        case "stored_tutorial_state":
                            {
                                stored_tutorial_state = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "stored_map_actions":
                            {
                                stored_map_actions.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stored_map_actions["):
                            {
                                stored_map_actions.Add(dataLine);
                                break;
                            }

                        case "clean_distance_counter":
                            {
                                clean_distance_counter = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "clean_distance_max":
                            {
                                clean_distance_max = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "no_cargo_damage_distance_counter":
                            {
                                no_cargo_damage_distance_counter = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "no_cargo_damage_distance_max":
                            {
                                no_cargo_damage_distance_max = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "no_violation_distance_counter":
                            {
                                no_violation_distance_counter = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "no_violation_distance_max":
                            {
                                no_violation_distance_max = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "total_real_time":
                            {
                                total_real_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "real_time_seconds":
                            {
                                real_time_seconds = dataLine;
                                break;
                            }

                        case "visited_cities":
                            {
                                visited_cities.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("visited_cities["):
                            {
                                visited_cities.Add(dataLine);
                                break;
                            }

                        case "visited_cities_count":
                            {
                                visited_cities_count.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("visited_cities_count["):
                            {
                                visited_cities_count.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "last_visited_city":
                            {
                                last_visited_city = dataLine;
                                break;
                            }

                        case "discovered_cutscene_items":
                            {
                                discovered_cutscene_items.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("discovered_cutscene_items["):
                            {
                                discovered_cutscene_items.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "discovered_cutscene_items_states":
                            {
                                discovered_cutscene_items_states.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("discovered_cutscene_items_states["):
                            {
                                discovered_cutscene_items_states.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "unlocked_dealers":
                            {
                                unlocked_dealers.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("unlocked_dealers["):
                            {
                                unlocked_dealers.Add(dataLine);
                                break;
                            }

                        case "unlocked_recruitments":
                            {
                                unlocked_recruitments.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("unlocked_recruitments["):
                            {
                                unlocked_recruitments.Add(dataLine);
                                break;
                            }

                        case "total_screeshot_count":
                            {
                                total_screeshot_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "undamaged_cargo_row":
                            {
                                undamaged_cargo_row = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "service_visit_count":
                            {
                                service_visit_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "last_service_pos":
                            {
                                last_service_pos = new SCS_Float_3(dataLine);
                                break;
                            }

                        case "gas_station_visit_count":
                            {
                                gas_station_visit_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "last_gas_station_pos":
                            {
                                last_gas_station_pos = new SCS_Float_3(dataLine);
                                break;
                            }

                        case "emergency_call_count":
                            {
                                emergency_call_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "ai_crash_count":
                            {
                                ai_crash_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "truck_color_change_count":
                            {
                                truck_color_change_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "red_light_fine_count":
                            {
                                red_light_fine_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "cancelled_job_count":
                            {
                                cancelled_job_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "total_fuel_litres":
                            {
                                total_fuel_litres = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "total_fuel_price":
                            {
                                total_fuel_price = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "transported_cargo_types":
                            {
                                transported_cargo_types.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("transported_cargo_types["):
                            {
                                transported_cargo_types.Add(dataLine);
                                break;
                            }

                        case "achieved_feats":
                            {
                                achieved_feats = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "discovered_roads":
                            {
                                discovered_roads = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "discovered_items":
                            {
                                discovered_items.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("discovered_items["):
                            {
                                discovered_items.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "drivers_offer":
                            {
                                drivers_offer.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("drivers_offer["):
                            {
                                drivers_offer.Add(dataLine);
                                break;
                            }

                        case "freelance_truck_offer":
                            {
                                freelance_truck_offer = dataLine;
                                break;
                            }

                        case "trucks_bought_online":
                            {
                                trucks_bought_online = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "special_cargo_timer":
                            {
                                special_cargo_timer = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "screen_access_list":
                            {
                                screen_access_list.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("screen_access_list["):
                            {
                                screen_access_list.Add(dataLine);
                                break;
                            }

                        case "driver_pool":
                            {
                                driver_pool.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("driver_pool["):
                            {
                                driver_pool.Add(dataLine);
                                break;
                            }

                        case "registry":
                            {
                                registry = dataLine;
                                break;
                            }

                        case "company_jobs_invitation_sent":
                            {
                                company_jobs_invitation_sent = bool.Parse(dataLine);
                                break;
                            }

                        case "company_check_hash":
                            {
                                company_check_hash = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "relations":
                            {
                                relations.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("relations["):
                            {
                                relations.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "bus_stops":
                            {
                                bus_stops.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("bus_stops["):
                            {
                                bus_stops.Add(dataLine);
                                break;
                            }

                        case "bus_job_log":
                            {
                                bus_job_log = dataLine;
                                break;
                            }

                        case "bus_experience_points":
                            {
                                bus_experience_points = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_total_distance":
                            {
                                bus_total_distance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_finished_job_count":
                            {
                                bus_finished_job_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_cancelled_job_count":
                            {
                                bus_cancelled_job_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_total_passengers":
                            {
                                bus_total_passengers = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_total_stops":
                            {
                                bus_total_stops = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_game_time":
                            {
                                bus_game_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_playing_time":
                            {
                                bus_playing_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        //v1.49

                        case "used_vehicle_assortment":
                            {
                                used_vehicle_assortment = dataLine;
                                break;
                            }

                        //v1.49

                        default:
                            {
                                // [fallback]
                                UnidentifiedLines.Add(currentLine);
                                break;
                            }
                    }
                }
                catch (Exception ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    IO_Utilities.ErrorLogWriter(WriteErrorMsg(ex.Message, tagLine, dataLine));
                    continue;   // [fix] do not abandon the rest of the block on one bad attribute
                }

                //Populate helping variables
                setPlayerSkillsArray();
            }
        }

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            //get data from helping variables
            getPlayerSkillsFromArray();

            //
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("economy : " + _nameless + " {");

            returnSB.AppendLine(" bank: " + bank);
            returnSB.AppendLine(" player: " + player);

            returnSB.AppendLine(" companies: " + companies.Count);
            for (int i = 0; i < companies.Count; i++)
                returnSB.AppendLine(" companies[" + i + "]: " + companies[i]);

            returnSB.AppendLine(" garages: " + garages.Count);
            for (int i = 0; i < garages.Count; i++)
                returnSB.AppendLine(" garages[" + i + "]: " + garages[i]);

            returnSB.AppendLine(" garage_ignore_list: " + garage_ignore_list.Count);
            for (int i = 0; i < garage_ignore_list.Count; i++)
                returnSB.AppendLine(" garage_ignore_list[" + i + "]: " + garage_ignore_list[i]);

            returnSB.AppendLine(" game_progress: " + game_progress);

            returnSB.AppendLine(" event_queue: " + event_queue);

            returnSB.AppendLine(" mail_ctrl: " + mail_ctrl);
            returnSB.AppendLine(" oversize_offer_ctrl: " + oversize_offer_ctrl);

            returnSB.AppendLine(" game_time: " + game_time.ToString());
            returnSB.AppendLine(" game_time_secs: " + game_time_secs.ToString());

            returnSB.AppendLine(" game_time_initial: " + game_time_initial.ToString());

            returnSB.AppendLine(" achievements_added: " + achievements_added.ToString());

            returnSB.AppendLine(" new_game: " + new_game.ToString().ToLower());

            returnSB.AppendLine(" total_distance: " + total_distance.ToString());

            returnSB.AppendLine(" experience_points: " + experience_points.ToString());

            returnSB.AppendLine(" adr: " + adr.ToString());
            returnSB.AppendLine(" long_dist: " + long_dist.ToString());
            returnSB.AppendLine(" heavy: " + heavy.ToString());
            returnSB.AppendLine(" fragile: " + fragile.ToString());
            returnSB.AppendLine(" urgent: " + urgent.ToString());
            returnSB.AppendLine(" mechanical: " + mechanical.ToString());

            returnSB.AppendLine(" user_colors: " + user_colors.Count);
            for (int i = 0; i < user_colors.Count; i++)
                returnSB.AppendLine(" user_colors[" + i + "]: " + user_colors[i].ToString());

            returnSB.AppendLine(" delivery_log: " + delivery_log);
            returnSB.AppendLine(" ferry_log: " + ferry_log);

            if (_version >= (byte)saveVTV.v147)
                returnSB.AppendLine(" police_offence_log: " + police_offence_log);

            returnSB.AppendLine(" stored_camera_mode: " + stored_camera_mode.ToString());
            returnSB.AppendLine(" stored_actor_state: " + stored_actor_state.ToString());
            returnSB.AppendLine(" stored_high_beam_style: " + stored_high_beam_style.ToString());
            returnSB.AppendLine(" stored_actor_windows_state: " + stored_actor_windows_state.ToString());
            returnSB.AppendLine(" stored_actor_wiper_mode: " + stored_actor_wiper_mode.ToString());
            returnSB.AppendLine(" stored_actor_retarder: " + stored_actor_retarder.ToString());

            if (_version < (byte)saveVTV.v146)
                returnSB.AppendLine(" stored_display_mode: " + stored_display_mode.ToString());

            if (_version >= (byte)saveVTV.v146)
            {
                returnSB.AppendLine(" stored_display_mode_on_dashboard: " + stored_display_mode_on_dashboard.ToString());
                returnSB.AppendLine(" stored_display_mode_on_gps: " + stored_display_mode_on_gps.ToString());
            }

            returnSB.AppendLine(" stored_dashboard_map_mode: " + stored_dashboard_map_mode.ToString());
            returnSB.AppendLine(" stored_world_map_zoom: " + stored_world_map_zoom.ToString());

            returnSB.AppendLine(" stored_online_job_id: " + stored_online_job_id.ToString());

            returnSB.AppendLine(" stored_online_gps_behind: " + stored_online_gps_behind.Count);
            for (int i = 0; i < stored_online_gps_behind.Count; i++)
                returnSB.AppendLine(" stored_online_gps_behind[" + i + "]: " + stored_online_gps_behind[i].ToString());

            returnSB.AppendLine(" stored_online_gps_ahead: " + stored_online_gps_ahead.Count);
            for (int i = 0; i < stored_online_gps_ahead.Count; i++)
                returnSB.AppendLine(" stored_online_gps_ahead[" + i + "]: " + stored_online_gps_ahead[i].ToString());

            returnSB.AppendLine(" stored_online_gps_behind_waypoints: " + stored_online_gps_behind_waypoints.Count);
            for (int i = 0; i < stored_online_gps_behind_waypoints.Count; i++)
                returnSB.AppendLine(" stored_online_gps_behind_waypoints[" + i + "]: " + stored_online_gps_behind_waypoints[i].ToString());

            returnSB.AppendLine(" stored_online_gps_ahead_waypoints: " + stored_online_gps_ahead_waypoints.Count);
            for (int i = 0; i < stored_online_gps_ahead_waypoints.Count; i++)
                returnSB.AppendLine(" stored_online_gps_ahead_waypoints[" + i + "]: " + stored_online_gps_ahead_waypoints[i].ToString());

            returnSB.AppendLine(" stored_online_gps_avoid_waypoints: " + stored_online_gps_avoid_waypoints.Count);
            for (int i = 0; i < stored_online_gps_avoid_waypoints.Count; i++)
                returnSB.AppendLine(" stored_online_gps_avoid_waypoints[" + i + "]: " + stored_online_gps_avoid_waypoints[i].ToString());

            returnSB.AppendLine(" stored_special_job: " + stored_special_job);
            returnSB.AppendLine(" police_ctrl: " + police_ctrl);

            returnSB.AppendLine(" stored_map_state: " + stored_map_state.ToString());
            returnSB.AppendLine(" stored_gas_pump_money: " + stored_gas_pump_money.ToString());

            returnSB.AppendLine(" stored_weather_change_timer: " + stored_weather_change_timer.ToString());

            returnSB.AppendLine(" stored_current_weather: " + stored_current_weather.ToString());
            returnSB.AppendLine(" stored_rain_wetness: " + stored_rain_wetness.ToString());
            returnSB.AppendLine(" time_zone: " + time_zone.ToString());

            returnSB.AppendLine(" time_zone_name: " + time_zone_name);

            returnSB.AppendLine(" last_ferry_position: " + last_ferry_position.ToString());

            returnSB.AppendLine(" stored_show_weigh: " + stored_show_weigh.ToString().ToLower());
            returnSB.AppendLine(" stored_need_to_weigh: " + stored_need_to_weigh.ToString().ToLower());

            returnSB.AppendLine(" stored_nav_start_pos: " + stored_nav_start_pos.ToString());
            returnSB.AppendLine(" stored_nav_end_pos: " + stored_nav_end_pos.ToString());

            returnSB.AppendLine(" stored_gps_behind: " + stored_gps_behind.Count);
            for (int i = 0; i < stored_gps_behind.Count; i++)
                returnSB.AppendLine(" stored_gps_behind[" + i + "]: " + stored_gps_behind[i].ToString());

            returnSB.AppendLine(" stored_gps_ahead: " + stored_gps_ahead.Count);
            for (int i = 0; i < stored_gps_ahead.Count; i++)
                returnSB.AppendLine(" stored_gps_ahead[" + i + "]: " + stored_gps_ahead[i].ToString());

            returnSB.AppendLine(" stored_gps_behind_waypoints: " + stored_gps_behind_waypoints.Count);
            for (int i = 0; i < stored_gps_behind_waypoints.Count; i++)
                returnSB.AppendLine(" stored_gps_behind_waypoints[" + i + "]: " + stored_gps_behind_waypoints[i].ToString());

            returnSB.AppendLine(" stored_gps_ahead_waypoints: " + stored_gps_ahead_waypoints.Count);
            for (int i = 0; i < stored_gps_ahead_waypoints.Count; i++)
                returnSB.AppendLine(" stored_gps_ahead_waypoints[" + i + "]: " + stored_gps_ahead_waypoints[i].ToString());

            returnSB.AppendLine(" stored_gps_avoid_waypoints: " + stored_gps_avoid_waypoints.Count);
            for (int i = 0; i < stored_gps_avoid_waypoints.Count; i++)
                returnSB.AppendLine(" stored_gps_avoid_waypoints[" + i + "]: " + stored_gps_avoid_waypoints[i].ToString());

            returnSB.AppendLine(" stored_start_tollgate_pos: " + stored_start_tollgate_pos.ToString());

            returnSB.AppendLine(" stored_tutorial_state: " + stored_tutorial_state.ToString());

            returnSB.AppendLine(" stored_map_actions: " + stored_map_actions.Count);
            for (int i = 0; i < stored_map_actions.Count; i++)
                returnSB.AppendLine(" stored_map_actions[" + i + "]: " + stored_map_actions[i]);

            returnSB.AppendLine(" clean_distance_counter: " + clean_distance_counter.ToString());
            returnSB.AppendLine(" clean_distance_max: " + clean_distance_max.ToString());
            returnSB.AppendLine(" no_cargo_damage_distance_counter: " + no_cargo_damage_distance_counter.ToString());
            returnSB.AppendLine(" no_cargo_damage_distance_max: " + no_cargo_damage_distance_max.ToString());
            returnSB.AppendLine(" no_violation_distance_counter: " + no_violation_distance_counter.ToString());
            returnSB.AppendLine(" no_violation_distance_max: " + no_violation_distance_max.ToString());

            returnSB.AppendLine(" total_real_time: " + total_real_time.ToString());
            returnSB.AppendLine(" real_time_seconds: " + real_time_seconds.ToString());

            returnSB.AppendLine(" visited_cities: " + visited_cities.Count);
            for (int i = 0; i < visited_cities.Count; i++)
                returnSB.AppendLine(" visited_cities[" + i + "]: " + visited_cities[i]);

            returnSB.AppendLine(" visited_cities_count: " + visited_cities_count.Count);
            for (int i = 0; i < visited_cities_count.Count; i++)
                returnSB.AppendLine(" visited_cities_count[" + i + "]: " + visited_cities_count[i].ToString());

            returnSB.AppendLine(" last_visited_city: " + last_visited_city);

            returnSB.AppendLine(" discovered_cutscene_items: " + discovered_cutscene_items.Count);
            for (int i = 0; i < discovered_cutscene_items.Count; i++)
                returnSB.AppendLine(" discovered_cutscene_items[" + i + "]: " + discovered_cutscene_items[i].ToString());

            returnSB.AppendLine(" discovered_cutscene_items_states: " + discovered_cutscene_items_states.Count);
            for (int i = 0; i < discovered_cutscene_items_states.Count; i++)
                returnSB.AppendLine(" discovered_cutscene_items_states[" + i + "]: " + discovered_cutscene_items_states[i].ToString());

            returnSB.AppendLine(" unlocked_dealers: " + unlocked_dealers.Count);
            for (int i = 0; i < unlocked_dealers.Count; i++)
                returnSB.AppendLine(" unlocked_dealers[" + i + "]: " + unlocked_dealers[i]);

            returnSB.AppendLine(" unlocked_recruitments: " + unlocked_recruitments.Count);
            for (int i = 0; i < unlocked_recruitments.Count; i++)
                returnSB.AppendLine(" unlocked_recruitments[" + i + "]: " + unlocked_recruitments[i]);

            returnSB.AppendLine(" total_screeshot_count: " + total_screeshot_count.ToString());

            returnSB.AppendLine(" undamaged_cargo_row: " + undamaged_cargo_row.ToString());

            returnSB.AppendLine(" service_visit_count: " + service_visit_count.ToString());
            returnSB.AppendLine(" last_service_pos: " + last_service_pos.ToString());

            returnSB.AppendLine(" gas_station_visit_count: " + gas_station_visit_count.ToString());
            returnSB.AppendLine(" last_gas_station_pos: " + last_gas_station_pos.ToString());

            returnSB.AppendLine(" emergency_call_count: " + emergency_call_count.ToString());
            returnSB.AppendLine(" ai_crash_count: " + ai_crash_count.ToString());

            returnSB.AppendLine(" truck_color_change_count: " + truck_color_change_count.ToString());

            returnSB.AppendLine(" red_light_fine_count: " + red_light_fine_count.ToString());

            returnSB.AppendLine(" cancelled_job_count: " + cancelled_job_count.ToString());

            returnSB.AppendLine(" total_fuel_litres: " + total_fuel_litres.ToString());
            returnSB.AppendLine(" total_fuel_price: " + total_fuel_price.ToString());

            returnSB.AppendLine(" transported_cargo_types: " + transported_cargo_types.Count);
            for (int i = 0; i < transported_cargo_types.Count; i++)
                returnSB.AppendLine(" transported_cargo_types[" + i + "]: " + transported_cargo_types[i]);

            returnSB.AppendLine(" achieved_feats: " + achieved_feats.ToString());
            returnSB.AppendLine(" discovered_roads: " + discovered_roads.ToString());

            returnSB.AppendLine(" discovered_items: " + discovered_items.Count);
            for (int i = 0; i < discovered_items.Count; i++)
                returnSB.AppendLine(" discovered_items[" + i + "]: " + discovered_items[i].ToString());

            returnSB.AppendLine(" drivers_offer: " + drivers_offer.Count);
            for (int i = 0; i < drivers_offer.Count; i++)
                returnSB.AppendLine(" drivers_offer[" + i + "]: " + drivers_offer[i]);

            if (_version >= 71)
            {
                returnSB.AppendLine(" used_vehicle_assortment: " + used_vehicle_assortment);
            }

            returnSB.AppendLine(" freelance_truck_offer: " + freelance_truck_offer);

            returnSB.AppendLine(" trucks_bought_online: " + trucks_bought_online.ToString());
            returnSB.AppendLine(" special_cargo_timer: " + special_cargo_timer.ToString());

            returnSB.AppendLine(" screen_access_list: " + screen_access_list.Count);
            for (int i = 0; i < screen_access_list.Count; i++)
                returnSB.AppendLine(" screen_access_list[" + i + "]: " + screen_access_list[i]);

            returnSB.AppendLine(" driver_pool: " + driver_pool.Count);
            for (int i = 0; i < driver_pool.Count; i++)
                returnSB.AppendLine(" driver_pool[" + i + "]: " + driver_pool[i]);

            returnSB.AppendLine(" registry: " + registry);

            returnSB.AppendLine(" company_jobs_invitation_sent: " + company_jobs_invitation_sent.ToString().ToLower());

            returnSB.AppendLine(" company_check_hash: " + company_check_hash.ToString());

            returnSB.AppendLine(" relations: " + relations.Count);
            for (int i = 0; i < relations.Count; i++)
                returnSB.AppendLine(" relations[" + i + "]: " + relations[i].ToString());

            returnSB.AppendLine(" bus_stops: " + bus_stops.Count);
            for (int i = 0; i < bus_stops.Count; i++)
                returnSB.AppendLine(" bus_stops[" + i + "]: " + bus_stops[i]);

            returnSB.AppendLine(" bus_job_log: " + bus_job_log);

            returnSB.AppendLine(" bus_experience_points: " + bus_experience_points.ToString());

            returnSB.AppendLine(" bus_total_distance: " + bus_total_distance.ToString());

            returnSB.AppendLine(" bus_finished_job_count: " + bus_finished_job_count.ToString());
            returnSB.AppendLine(" bus_cancelled_job_count: " + bus_cancelled_job_count.ToString());

            returnSB.AppendLine(" bus_total_passengers: " + bus_total_passengers.ToString());
            returnSB.AppendLine(" bus_total_stops: " + bus_total_stops.ToString());

            returnSB.AppendLine(" bus_game_time: " + bus_game_time.ToString());
            returnSB.AppendLine(" bus_playing_time: " + bus_playing_time.ToString());

            // [fallback] append attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);
            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }

        //Methods Support
        internal void setPlayerSkillsArray()
        {
            _playerSkills = new SaveNumber[6] { adr, long_dist, heavy, fragile, urgent, mechanical};
        }

        internal void getPlayerSkillsFromArray()
        {
            adr = _playerSkills[0];
            long_dist = _playerSkills[1];
            heavy = _playerSkills[2];
            fragile = _playerSkills[3];
            urgent = _playerSkills[4];
            mechanical = _playerSkills[5];
        }

        /// <summary>
        /// 游戏等级表描述的最高等级。等于该值仍为正常等级并写回；高于该值仅在显示时外推，
        /// setPlayerExp 提前返回，不写回存档。
        /// </summary>
        private const int MaxSupportedLevel = 150;

        /// <summary>
        /// How far past a level's start line the written XP sits (1 = the first XP of the level).
        /// Writing the exact boundary leaves the game's level counter ambiguous, so a profile
        /// edited up from level 0 can still be read as level N-1 and receive no skill point.
        /// </summary>
        private const int PlayerLevelEntryOffsetXp = 1;

        internal int[] getPlayerLvl()
        {
            int currentLvl = 0;
            SaveNumber threshold = 0;
            int finalThreshold = Globals.PlayerLevelUps[Globals.PlayerLevelUps.Length - 1];

            foreach (int lvlstep in Globals.PlayerLevelUps)
            {
                SaveNumber nextThreshold = threshold + lvlstep;

                if (experience_points < nextThreshold)
                    return new int[] { currentLvl, nextThreshold.ClampToInt32() };

                threshold = nextThreshold;
                currentLvl++;
            }

            // 表外每级消耗与最后一级相同。threshold 存当前等级起点，等级为剩余经验可容纳的完整步数。
            if (finalThreshold > 0 && threshold <= experience_points)
            {
                System.Numerics.BigInteger remaining = experience_points.Value - threshold.Value;
                System.Numerics.BigInteger steps = remaining / finalThreshold;
                System.Numerics.BigInteger room = int.MaxValue - currentLvl;

                if (steps >= room)
                    return new int[] { int.MaxValue, int.MaxValue };

                currentLvl += (int)steps;
                threshold += (SaveNumber)(steps * finalThreshold);

                long nextThreshold = threshold.ClampToInt64() + finalThreshold;

                return new int[]
                {
                    currentLvl,
                    nextThreshold > int.MaxValue ? int.MaxValue : (int)nextThreshold
                };
            }

            return new int[] { currentLvl, threshold.ClampToInt32() };
        }

internal void setPlayerExp(int _plLvl)
        {
            // Level N is written as the first XP that belongs to it (level 0 = 0 XP, level 1 =
            // first step + PlayerLevelEntryOffsetXp). The ladder puts a level's start exactly on
            // the boundary value, but that value is ambiguous for the game's level counter: a
            // counter that only advances once XP passes the threshold still reads level N-1 there
            // and hands out no skill point, which is why a profile edited up from level 0 could
            // not spend anything. One XP inside the level reads as level N under either rule, and
            // the editor still shows exactly the level that was requested.
            int ladderLen = Globals.PlayerLevelUps.Length;
            int lastStep = Globals.PlayerLevelUps[ladderLen - 1];

            // 等级表无法描述 150 以上；经验值超出 150 的存档保留原值，不降级。
            if (getPlayerLvl()[0] > MaxSupportedLevel)
                return;

            SaveNumber experience = 0;

            if (_plLvl < 0)
                _plLvl = 0;

            if (_plLvl > MaxSupportedLevel)
                _plLvl = MaxSupportedLevel;

for (int i = 0; i < _plLvl; i++)
            {
                if (i < ladderLen)
                    experience += Globals.PlayerLevelUps[i];
                else
                    experience += lastStep;
            }

// Land one XP inside the level instead of on its boundary (see the note above).
            if (_plLvl > 0)
                experience += PlayerLevelEntryOffsetXp;

            experience_points = experience;

            // XP alone is not enough for the edited level to hand out its skill points: while the
            // profile still lists "screen.skills" the game treats the skill screen as already
            // opened and shows the new level without granting anything to spend. A save made after
            // an in-game level-up has no such entry. See ClearSkillScreenAccess.
            ClearSkillScreenAccess();
        }

        /// <summary>
        /// 检查技能菜单是否仍处于"已解锁/已访问"状态（存档里还残留 screen.skills）。
        /// </summary>
        /// <remarks>
        /// 方案来源：哔哩哔哩 UP 主 I64I，视频 BV1ezVEeKE9D。
        /// 存档残留 screen.skills 时游戏不会发放技能点；清理后重新结算。
        /// 保存时仅对未解锁且有残留的存档执行一次清理。
        /*
        1. 打开存档文件找到代码screen.skills
        2. 删除这一行screen_access_list[?]: "screen.skills"
        3. screen_access_list: 这里的值减去1
        4. 把 screen_access_list: 下面的中括号按部就班排好序
        */
        /// </remarks>
        internal bool IsSkillScreenAccessLocked()
        {
            if (screen_access_list != null &&
                screen_access_list.Any(x => (x ?? "").Trim().Trim('"') == "screen.skills"))
                return true;

            return HasRawScreenEntry("screen_visit_list", "screen.skills");
        }

        /// <summary>
        /// 检查未建模的原始列表里是否含有指定值（如 screen_visit_list 中的 screen.skills）。
        /// </summary>
        private bool HasRawScreenEntry(string _listName, string _value)
        {
            if (UnidentifiedLines == null || UnidentifiedLines.Count == 0)
                return false;

            string headerPrefix = _listName + ":";
            string itemPrefix = _listName + "[";

            for (int start = 0; start < UnidentifiedLines.Count; start++)
            {
                if (!(UnidentifiedLines[start] ?? "").Trim().StartsWith(headerPrefix))
                    continue;

                for (int i = start + 1; i < UnidentifiedLines.Count; i++)
                {
                    string line = (UnidentifiedLines[i] ?? "").Trim();

                    if (!line.StartsWith(itemPrefix))
                        break;

                    int separator = line.IndexOf("]:", StringComparison.Ordinal);
                    string value = separator >= 0 ? line.Substring(separator + 2).Trim() : "";

                    if (value.Trim('"') == _value)
                        return true;
                }

                return false;
            }

            return false;
        }

        /// <summary>
        /// Removes the "screen.skills" entry from <see cref="screen_access_list"/>.
        /// </summary>
        /// <remarks>
        /// 方案来源：哔哩哔哩 UP 主 I64I，视频 BV1ezVEeKE9D。
        /// 具体操作（对应附录）：
        ///   1. 打开存档文件找到代码 screen.skills；
        ///   2. 删除这一行 screen_access_list[?]: "screen.skills"；
        ///   3. screen_access_list: 这里的值减去 1；
        ///   4. 把 screen_access_list: 下面的中括号按部就班排好序。
        /// 本方法同时处理 screen_visit_list（它不在类型化模型里，走 UnidentifiedLines 原样回写）。
        /// 数量与下标由 PrintOut 从 List.Count 重新生成，因此删除后自动完成减一与重排。
        /// </remarks>
        internal int ClearSkillScreenAccess()
        {
            return RemoveScreenEntry(screen_access_list) + RemoveRawScreenEntry("screen_visit_list");
        }

        /// <summary>
        /// Removes the "screen.skills" entry from a list that is not part of the typed model.
        /// </summary>
        /// <remarks>
        /// <c>screen_visit_list</c> is parsed into <see cref="SiiNBlockCore.UnidentifiedLines"/> and
        /// re-emitted verbatim, so its entry has to be filtered there. The header count and the
        /// <c>[i]</c> indexes are rebuilt so the block stays consistent.
        /// </remarks>
        private int RemoveRawScreenEntry(string _listName)
        {
            if (UnidentifiedLines == null || UnidentifiedLines.Count == 0)
                return 0;

            string headerPrefix = _listName + ":";
            string itemPrefix = _listName + "[";

            for (int start = 0; start < UnidentifiedLines.Count; start++)
            {
                if (!(UnidentifiedLines[start] ?? "").Trim().StartsWith(headerPrefix))
                    continue;

                int end = start + 1;

                while (end < UnidentifiedLines.Count &&
                       (UnidentifiedLines[end] ?? "").Trim().StartsWith(itemPrefix))
                    end++;

                List<string> values = new List<string>();
                int removed = 0;

                for (int i = start + 1; i < end; i++)
                {
                    string line = (UnidentifiedLines[i] ?? "").Trim();
                    int separator = line.IndexOf("]:", StringComparison.Ordinal);
                    string value = separator >= 0 ? line.Substring(separator + 2).Trim() : "";

                    if (value.Trim('"') == "screen.skills")
                        removed++;
                    else
                        values.Add(value);
                }

                List<string> rebuilt = new List<string>();
                rebuilt.Add(" " + _listName + ": " + values.Count.ToString());

                for (int i = 0; i < values.Count; i++)
                    rebuilt.Add(" " + _listName + "[" + i.ToString() + "]: " + values[i]);

                UnidentifiedLines.RemoveRange(start, end - start);
                UnidentifiedLines.InsertRange(start, rebuilt);

                return removed;
            }

            return 0;
        }

        private static int RemoveScreenEntry(List<string> _list)
        {
            if (_list == null)
                return 0;

            int removed = 0;

            for (int i = _list.Count - 1; i >= 0; i--)
            {
                string entry = (_list[i] ?? "").Trim().Trim('"');

                if (entry == "screen.skills")
                {
                    _list.RemoveAt(i);
                    removed++;
                }
            }

            return removed;
        }
    }
}