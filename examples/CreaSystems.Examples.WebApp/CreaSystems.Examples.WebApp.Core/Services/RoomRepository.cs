//-------------------------------------------------------------------------------------------------------
// <copyright file="RoomRepository.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Globalization;
using System.Text;
using CreaSystems.MqttBroker.Web.Services;
using CreaSystems.Examples.WebApp.Core.Models;

#endregion

namespace CreaSystems.Examples.WebApp.Core.Services
{
    /// <summary>
    /// Stores the rooms in one JSON file.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="RoomRepository"/> class.
    /// </remarks>
    /// <param name="filePath">The path of the rooms file.</param>
    public sealed class RoomRepository(string filePath)
    {
        #region Variables

        /// <summary>
        /// The configuration key of the rooms file.
        /// </summary>
        public const string _roomsFilePathKey = "Storage:RoomsFilePath";

        /// <summary>
        /// The rooms file used when none is configured.
        /// </summary>
        public const string _defaultRoomsFilePath = "App_Data/rooms.json";

        /// <summary>
        /// The JSON file store for rooms.
        /// </summary>
        private readonly JsonFileStore<List<Room>> _store = new(filePath);

        /// <summary>
        /// The mutex that serializes file access.
        /// </summary>
        private readonly SemaphoreSlim _lock = new(1, 1);

        #endregion

        #region Events

        /// <summary>
        /// Raised after rooms were added, changed or removed.
        /// </summary>
        public event Func<Task>? RoomsChanged;

        #endregion

        #region Methods

        /// <summary>
        /// Returns all rooms.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The rooms.</returns>
        public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                return [.. await LoadAsync(cancellationToken)];
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Returns one room.
        /// </summary>
        /// <param name="id">The room identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The room, or <see langword="null"/>.</returns>
        public async Task<Room?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                return (await LoadAsync(cancellationToken)).Find(room => room.Id == id);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Adds a room. The device identifier must be unique.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task AddAsync(Room room, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(room);

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<Room> rooms = await LoadAsync(cancellationToken);
                EnsureDeviceIdIsUnique(rooms, room);
                rooms.Add(room);
                await _store.SaveAsync(rooms, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }

            await NotifyChangedAsync();
        }

        /// <summary>
        /// Replaces a room.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task UpdateAsync(Room room, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(room);

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<Room> rooms = await LoadAsync(cancellationToken);
                int index = rooms.FindIndex(candidate => candidate.Id == room.Id);

                if (index < 0)
                {
                    throw new InvalidOperationException($"Room {room.Id} does not exist.");
                }

                EnsureDeviceIdIsUnique(rooms, room);
                rooms[index] = room;
                await _store.SaveAsync(rooms, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }

            await NotifyChangedAsync();
        }

        /// <summary>
        /// Removes a room.
        /// </summary>
        /// <param name="id">The room identifier.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<Room> rooms = await LoadAsync(cancellationToken);
                rooms.RemoveAll(room => room.Id == id);
                await _store.SaveAsync(rooms, cancellationToken);
            }
            finally
            {
                _lock.Release();
            }

            await NotifyChangedAsync();
        }

        /// <summary>
        /// Builds a unique room key from the name. Collisions get a numeric suffix.
        /// </summary>
        /// <param name="name">The room name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The room key.</returns>
        public async Task<string> CreateRoomKeyAsync(string name, CancellationToken cancellationToken = default)
        {
            string slug = CreateSlug(name);

            await _lock.WaitAsync(cancellationToken);

            try
            {
                List<Room> rooms = await LoadAsync(cancellationToken);
                string candidate = slug;
                int suffix = 2;

                while (rooms.Exists(room => room.SubscribeTopic.Contains($"/{candidate}/", StringComparison.Ordinal)))
                {
                    candidate = slug + "-" + suffix.ToString(CultureInfo.InvariantCulture);
                    suffix++;
                }

                return candidate;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Rejects a device identifier that another room already uses.
        /// </summary>
        /// <param name="rooms">The current rooms.</param>
        /// <param name="room">The room being added or updated.</param>
        private static void EnsureDeviceIdIsUnique(List<Room> rooms, Room room)
        {
            if (rooms.Exists(candidate => candidate.Id != room.Id && candidate.DeviceId == room.DeviceId))
            {
                throw new InvalidOperationException($"DeviceId {room.DeviceId} is already assigned to another room.");
            }
        }

        /// <summary>
        /// Turns a room name into a topic segment.
        /// </summary>
        /// <param name="name">The room name.</param>
        /// <returns>The slug.</returns>
        private static string CreateSlug(string name)
        {
            StringBuilder slug = new();

            foreach (char character in name.Trim().ToLowerInvariant())
            {
                if (char.IsAsciiLetterOrDigit(character))
                {
                    slug.Append(character);
                }
                else if (char.IsWhiteSpace(character) || character == '-' || character == '_')
                {
                    slug.Append('-');
                }
            }

            string result = slug.ToString().Trim('-');
            return result.Length == 0 ? "raum" : result;
        }

        /// <summary>
        /// Loads the rooms from disk.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The rooms.</returns>
        private Task<List<Room>> LoadAsync(CancellationToken cancellationToken)
            => _store.LoadAsync([], cancellationToken);

        /// <summary>
        /// Raises <see cref="RoomsChanged"/>.
        /// </summary>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        private async Task NotifyChangedAsync()
        {
            Func<Task>? handler = RoomsChanged;

            if (handler is not null)
            {
                await handler();
            }
        }

        #endregion
    }
}
