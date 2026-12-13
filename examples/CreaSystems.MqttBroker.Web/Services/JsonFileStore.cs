//-------------------------------------------------------------------------------------------------------
// <copyright file="JsonFileStore.cs" company="CREA SYSTEMS Electronic GmbH">
// Copyright (c) CREA SYSTEMS Electronic GmbH. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------------

#region Namespaces

using System.Text.Json;

#endregion

namespace CreaSystems.MqttBroker.Web.Services
{
    /// <summary>
    /// Reads and writes one JSON document. Access is serialized per instance.
    /// </summary>
    /// <typeparam name="T">The document type.</typeparam>
    public sealed class JsonFileStore<T>
        where T : class
    {
        #region Variables

        /// <summary>
        /// The JSON serializer options used for file persistence.
        /// </summary>
        private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

        /// <summary>
        /// The mutex that serializes file access.
        /// </summary>
        private readonly SemaphoreSlim _fileLock = new(1, 1);

        /// <summary>
        /// The path of the JSON file.
        /// </summary>
        private readonly string _filePath;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="JsonFileStore{T}"/> class.
        /// </summary>
        /// <param name="filePath">The absolute or relative path of the JSON file.</param>
        public JsonFileStore(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            _filePath = filePath;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Loads the document or returns the fallback when the file does not exist.
        /// </summary>
        /// <param name="fallback">The value returned for a missing file.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The loaded document.</returns>
        public async Task<T> LoadAsync(T fallback, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(fallback);

            await _fileLock.WaitAsync(cancellationToken);

            try
            {
                if (!File.Exists(_filePath))
                {
                    return fallback;
                }

                await using FileStream stream = File.OpenRead(_filePath);
                T? document = await JsonSerializer.DeserializeAsync<T>(stream, _serializerOptions, cancellationToken);

                return document ?? fallback;
            }
            finally
            {
                _fileLock.Release();
            }
        }

        /// <summary>
        /// Writes the document, creating the directory when needed.
        /// </summary>
        /// <param name="document">The document.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
        public async Task SaveAsync(T document, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(document);

            await _fileLock.WaitAsync(cancellationToken);

            try
            {
                string? directory = Path.GetDirectoryName(_filePath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await using FileStream stream = File.Create(_filePath);
                await JsonSerializer.SerializeAsync(stream, document, _serializerOptions, cancellationToken);
            }
            finally
            {
                _fileLock.Release();
            }
        }

        #endregion
    }
}
