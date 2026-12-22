// Shared TypedDict contracts for the VigMate admin dashboard

export interface AdminProfile {
  id: string;
  username: string;
  display_name: string;
  rating: number;
  games_played: number;
  games_won: number;
  created_at: string;
  is_admin: boolean;
  is_banned: boolean;
}

export interface AdminMatchRecord {
  match_id: string;
  white_player_id: string;
  black_player_id: string;
  white_username: string;
  black_username: string;
  time_control: string;
  result: string;
  end_reason: string;
  ended_at: string;
  white_rating_before: number;
  white_rating_after: number;
  black_rating_before: number;
  black_rating_after: number;
}

export interface AdminReport {
  report_id: string;
  reporter_id: string;
  reported_id: string;
  reporter_username: string;
  reported_username: string;
  reason: string;
  details: string | null;
  match_id: string | null;
  status: "Pending" | "Reviewed" | "Dismissed" | "ActionTaken";
  created_at: string;
  reviewed_at: string | null;
}

export interface AnalyticsSummary {
  dau: number;
  matches_today: number;
  rewarded_ads_today: number;
  ad_completion_rate: number;
  new_signups_today: number;
  active_matches_now: number;
}
