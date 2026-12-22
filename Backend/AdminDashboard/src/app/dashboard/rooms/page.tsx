export default function RoomsPage() {
  return (
    <div>
      <h1 className="text-2xl font-bold text-white mb-6">Active Rooms</h1>
      <div className="bg-gray-800 rounded-xl p-5 border border-gray-700">
        <p className="text-gray-400 text-sm">
          Live room data is served by the match service WebSocket server.<br />
          Connect this page to <code className="text-yellow-400">MATCH_SERVICE_URL</code> to list active rooms.<br />
          See <code>Backend/MatchService/src/room/roomManager.js</code>.
        </p>
      </div>
    </div>
  );
}
