using System;
using System.Collections.Generic;
using System.Linq;
using Zenova.Core.Models;

namespace Zenova.Core.Services
{
    public sealed class MessagingAndSocialService
    {
        private readonly List<ChatMessage> _messages = new();
        private readonly Dictionary<string, GroupSpace> _groupsById = new();
        private readonly Dictionary<string, CallSession> _callsById = new();
        private readonly Dictionary<string, HashSet<string>> _pendingFriendRequests = new();

        // --- Friends & Followers ---

        public void FollowUser(UserProfile follower, UserProfile target)
        {
            if (follower.UserId == target.UserId) return;
            target.FollowerIds.Add(follower.UserId);
        }

        public void UnfollowUser(UserProfile follower, UserProfile target)
        {
            target.FollowerIds.Remove(follower.UserId);
        }

        public bool SendFriendRequest(string fromUserId, string toUserId)
        {
            if (fromUserId == toUserId) return false;
            if (!_pendingFriendRequests.TryGetValue(toUserId, out var incoming))
            {
                incoming = new HashSet<string>();
                _pendingFriendRequests[toUserId] = incoming;
            }
            return incoming.Add(fromUserId);
        }

        public bool AcceptFriendRequest(UserProfile currentUser, UserProfile requester)
        {
            if (!_pendingFriendRequests.TryGetValue(currentUser.UserId, out var incoming) ||
                !incoming.Remove(requester.UserId))
            {
                return false;
            }

            currentUser.FriendIds.Add(requester.UserId);
            requester.FriendIds.Add(currentUser.UserId);
            currentUser.FollowerIds.Add(requester.UserId);
            requester.FollowerIds.Add(currentUser.UserId);
            return true;
        }

        // --- Private Chats (Strictly Only Participants Can View) ---

        public ChatMessage SendPrivateMessage(
            string senderId,
            string recipientId,
            string body,
            string? audioNoteUrl = null,
            bool isViewOnce = false)
        {
            var msg = new ChatMessage
            {
                SenderId = senderId,
                RecipientOrGroupId = recipientId,
                IsGroupMessage = false,
                IsViewOnce = isViewOnce,
                HasBeenViewed = false,
                AudioNoteUrl = audioNoteUrl,
                Body = body,
                SentAtUtc = DateTime.UtcNow
            };

            _messages.Add(msg);
            return msg;
        }

        public IReadOnlyList<ChatMessage> GetPrivateConversation(string userAId, string userBId)
        {
            return _messages
                .Where(m => !m.IsGroupMessage &&
                    ((m.SenderId == userAId && m.RecipientOrGroupId == userBId) ||
                     (m.SenderId == userBId && m.RecipientOrGroupId == userAId)))
                .OrderBy(m => m.SentAtUtc)
                .Select(m =>
                {
                    // Hide content once a view-once message has already been opened
                    if (m.IsViewOnce && m.HasBeenViewed)
                    {
                        return new ChatMessage
                        {
                            MessageId = m.MessageId,
                            SenderId = m.SenderId,
                            RecipientOrGroupId = m.RecipientOrGroupId,
                            IsGroupMessage = false,
                            IsViewOnce = true,
                            HasBeenViewed = true,
                            AudioNoteUrl = null,
                            Body = "[View-once message opened]",
                            SentAtUtc = m.SentAtUtc
                        };
                    }
                    return m;
                })
                .ToList();
        }

        public ChatMessage? OpenMessage(string messageId, string viewerId)
        {
            var msg = _messages.FirstOrDefault(m => m.MessageId == messageId);
            if (msg == null) return null;

            if (!msg.IsGroupMessage)
            {
                // Strict privacy: only the sender or intended recipient may open
                bool isParticipant = msg.SenderId == viewerId || msg.RecipientOrGroupId == viewerId;
                if (!isParticipant) return null;
            }
            else
            {
                if (!_groupsById.TryGetValue(msg.RecipientOrGroupId, out var group) ||
                    !group.MemberIds.Contains(viewerId))
                {
                    return null;
                }
            }

            if (msg.IsViewOnce && viewerId != msg.SenderId)
            {
                msg.HasBeenViewed = true;
            }

            return msg;
        }

        // --- Group Chats & Group Posting Spaces ---

        public GroupSpace CreateGroup(string ownerId, string name, IEnumerable<string>? initialMemberIds = null)
        {
            var group = new GroupSpace
            {
                OwnerId = ownerId,
                Name = name.Trim()
            };
            group.MemberIds.Add(ownerId);

            if (initialMemberIds != null)
            {
                foreach (var memberId in initialMemberIds)
                {
                    group.MemberIds.Add(memberId);
                }
            }

            _groupsById[group.GroupId] = group;
            return group;
        }

        public bool AddMemberToGroup(string groupId, string requesterId, string newMemberId)
        {
            if (!_groupsById.TryGetValue(groupId, out var group)) return false;
            if (!group.MemberIds.Contains(requesterId)) return false;
            return group.MemberIds.Add(newMemberId);
        }

        public ChatMessage? SendGroupMessage(
            string senderId,
            string groupId,
            string body,
            string? audioNoteUrl = null,
            bool isViewOnce = false)
        {
            if (!_groupsById.TryGetValue(groupId, out var group) || !group.MemberIds.Contains(senderId))
                return null;

            var msg = new ChatMessage
            {
                SenderId = senderId,
                RecipientOrGroupId = groupId,
                IsGroupMessage = true,
                IsViewOnce = isViewOnce,
                HasBeenViewed = false,
                AudioNoteUrl = audioNoteUrl,
                Body = body,
                SentAtUtc = DateTime.UtcNow
            };

            _messages.Add(msg);
            return msg;
        }

        public IReadOnlyList<ChatMessage> GetGroupMessages(string groupId, string requesterId)
        {
            if (!_groupsById.TryGetValue(groupId, out var group) || !group.MemberIds.Contains(requesterId))
                return Array.Empty<ChatMessage>();

            return _messages
                .Where(m => m.IsGroupMessage && m.RecipientOrGroupId == groupId)
                .OrderBy(m => m.SentAtUtc)
                .ToList();
        }

        // --- Voice & Video Calls ---

        public CallSession StartCall(string callerId, string calleeId, CallMediaType mediaType)
        {
            var call = new CallSession
            {
                CallerId = callerId,
                CalleeId = calleeId,
                MediaType = mediaType,
                State = CallState.Ringing,
                StartedAtUtc = DateTime.UtcNow
            };

            _callsById[call.CallId] = call;
            return call;
        }

        public bool AnswerCall(string callId, string calleeId)
        {
            if (!_callsById.TryGetValue(callId, out var call) || call.CalleeId != calleeId)
                return false;

            if (call.State != CallState.Ringing) return false;
            call.State = CallState.Connected;
            call.ConnectedAtUtc = DateTime.UtcNow;
            return true;
        }

        public bool EndOrDeclineCall(string callId, string userId, bool decline = false)
        {
            if (!_callsById.TryGetValue(callId, out var call)) return false;
            if (call.CallerId != userId && call.CalleeId != userId) return false;

            call.State = decline && call.State == CallState.Ringing ? CallState.Declined : CallState.Ended;
            call.EndedAtUtc = DateTime.UtcNow;
            return true;
        }

        // --- Monetization Summary (1,000 Followers -> 5 KES per 100 Views) ---

        public MonetizationReport GetMonetizationReport(UserProfile user)
        {
            bool eligible = MonetizationCalculator.IsEligible(user);
            decimal earned = MonetizationCalculator.CalculateEarningsKes(user);
            int remainder = user.VerifiedViewsCount % MonetizationCalculator.ViewBlockSize;
            int viewsNeeded = remainder == 0
                ? MonetizationCalculator.ViewBlockSize
                : MonetizationCalculator.ViewBlockSize - remainder;

            return new MonetizationReport
            {
                UserId = user.UserId,
                FollowerCount = user.FollowerIds.Count,
                MinimumFollowersRequired = MonetizationCalculator.MinimumFollowersRequired,
                IsEligible = eligible,
                VerifiedViews = user.VerifiedViewsCount,
                ViewsPerBlock = MonetizationCalculator.ViewBlockSize,
                KesPerBlock = MonetizationCalculator.KesPerViewBlock,
                TotalEarnedKes = earned,
                ViewsUntilNextBlock = viewsNeeded
            };
        }
    }
}
