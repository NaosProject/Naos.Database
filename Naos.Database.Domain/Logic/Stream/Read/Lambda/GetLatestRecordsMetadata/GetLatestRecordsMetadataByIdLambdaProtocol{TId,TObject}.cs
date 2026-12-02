// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GetLatestRecordsMetadataByIdLambdaProtocol{TId,TObject}.cs" company="Naos Project">
//    Copyright (c) Naos Project 2019. All rights reserved.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Naos.Database.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using OBeautifulCode.Type;

    /// <summary>
    /// Implements <see cref="IGetLatestRecordsMetadataById{TId, TObject}"/> by protocolizing a lambda.
    /// </summary>
    /// <typeparam name="TId">The type of the identifier of the object.</typeparam>
    /// <typeparam name="TObject">The type of the object.</typeparam>
    public class GetLatestRecordsMetadataByIdLambdaProtocol<TId, TObject> :
        LambdaReturningProtocol<GetLatestRecordsMetadataByIdOp<TId, TObject>, IReadOnlyList<StreamRecordMetadata<TId>>>,
        IGetLatestRecordsMetadataById<TId, TObject>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GetLatestRecordsMetadataByIdLambdaProtocol{TId, TObject}"/> class.
        /// </summary>
        /// <param name="synchronousLambda">The lambda to protocol the operation.</param>
        public GetLatestRecordsMetadataByIdLambdaProtocol(
            Func<GetLatestRecordsMetadataByIdOp<TId, TObject>, IReadOnlyList<StreamRecordMetadata<TId>>> synchronousLambda)
            : base(synchronousLambda)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GetLatestRecordsMetadataByIdLambdaProtocol{TId, TObject}"/> class.
        /// </summary>
        /// <param name="asynchronousLambda">The lambda to protocol the operation.</param>
        public GetLatestRecordsMetadataByIdLambdaProtocol(
            Func<GetLatestRecordsMetadataByIdOp<TId, TObject>, Task<IReadOnlyList<StreamRecordMetadata<TId>>>> asynchronousLambda)
            : base(asynchronousLambda)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GetLatestRecordsMetadataByIdLambdaProtocol{TId, TObject}"/> class.
        /// </summary>
        /// <param name="synchronousLambda">The synchronous lambda to protocol the operation.</param>
        /// <param name="asynchronousLambda">The asynchronous lambda to protocol the operation.</param>
        public GetLatestRecordsMetadataByIdLambdaProtocol(
            Func<GetLatestRecordsMetadataByIdOp<TId, TObject>, IReadOnlyList<StreamRecordMetadata<TId>>> synchronousLambda,
            Func<GetLatestRecordsMetadataByIdOp<TId, TObject>, Task<IReadOnlyList<StreamRecordMetadata<TId>>>> asynchronousLambda)
            : base(synchronousLambda, asynchronousLambda)
        {
        }
    }
}
