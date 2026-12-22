/**
 * Matchmaking queue.
 *
 * Players join by time control. When two players with the same time control
 * are queued, they are matched and a new MatchSession is created.
 *
 * Anti-abuse: a player can only be in one queue at a time.
 */

const { randomUUID } = require('crypto');
const { MatchSession } = require('../session/matchSession');

class MatchmakingQueue {
  constructor() {
    // Map<timeControl, Array<{ ws, userId, username, queuedAt }>>
    this._queues = new Map();
    // Map<userId, timeControl> — prevents double-queuing
    this._playerQueue = new Map();
  }

  /**
   * Add a player to the queue for the given time control.
   * Returns a MatchSession if a match was found immediately, else null.
   */
  enqueue(ws, userId, username, timeControl) {
    // Remove from any existing queue first
    this.dequeue(userId);

    const bucket = this._getOrCreateBucket(timeControl);
    bucket.push({ ws, userId, username, queuedAt: Date.now() });
    this._playerQueue.set(userId, timeControl);

    console.log(`[Queue] ${username} joined ${timeControl} queue (${bucket.length} waiting)`);

    // Try to match
    if (bucket.length >= 2) {
      const white = bucket.shift();
      const black = bucket.shift();
      this._playerQueue.delete(white.userId);
      this._playerQueue.delete(black.userId);

      const session = new MatchSession(
        randomUUID(),
        white.ws, white.userId, white.username,
        black.ws, black.userId, black.username,
        timeControl
      );
      return session;
    }

    return null;
  }

  /**
   * Remove a player from their current queue. Returns true if removed.
   */
  dequeue(userId) {
    const tc = this._playerQueue.get(userId);
    if (!tc) return false;

    const bucket = this._queues.get(tc);
    if (bucket) {
      const idx = bucket.findIndex(e => e.userId === userId);
      if (idx >= 0) bucket.splice(idx, 1);
    }

    this._playerQueue.delete(userId);
    return true;
  }

  isQueued(userId) {
    return this._playerQueue.has(userId);
  }

  _getOrCreateBucket(tc) {
    if (!this._queues.has(tc)) this._queues.set(tc, []);
    return this._queues.get(tc);
  }
}

module.exports = { MatchmakingQueue };
