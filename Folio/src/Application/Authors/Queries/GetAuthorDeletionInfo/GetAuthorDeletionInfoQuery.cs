// src/Application/Authors/Queries/GetAuthorDeletionInfo/GetAuthorDeletionInfoQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Authors.Queries.GetAuthorDeletionInfo;

public sealed record GetAuthorDeletionInfoQuery(long AuthorId) : IRequest<AuthorDeletionInfoDto?>;
