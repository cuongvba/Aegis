using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Application.Interfaces;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Data;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aegis.API.Controllers
{
    public class UpsertUnifiedAssetDto
    {
        public Guid? Id { get; set; }
        public string AssetCode { get; set; } = string.Empty;
        public string AssetType { get; set; } = "INFORMATION";
        public string SubType { get; set; } = "DATA_RECORD";
        public string OrgTier { get; set; } = "ORG";
        public Guid? ParentSystemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Classification { get; set; } = "INTERNAL";
        public string Status { get; set; } = "ACTIVE";
        public string OwnerUnit { get; set; } = string.Empty;
        public string Custodian { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string AcquiredDate { get; set; } = string.Empty;
        public string ControlNote { get; set; } = string.Empty;
        public string AttributesJson { get; set; } = "{}";
    }

    public class UpsertAssetSchemaFieldDto
    {
        public string SubType { get; set; } = "WORKSTATION_PC";
        public string FieldKey { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string DataType { get; set; } = "text";
        public List<string> Options { get; set; } = new();
        public string ExcelHeader { get; set; } = string.Empty;
        public bool ShowInTable { get; set; }
        public int DisplayOrder { get; set; }
    }

    [ApiController]
    [Route("api/isms/unified-assets")]
    public class UnifiedAssetsController : ControllerBase
    {
        private readonly AegisDbContext _db;
        private readonly ITenantContext _tenant;
        private readonly UnifiedAssetGraphService _graph;

        public UnifiedAssetsController(AegisDbContext db, ITenantContext tenant, UnifiedAssetGraphService graph)
        {
            _db = db;
            _tenant = tenant;
            _graph = graph;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> List(
            [FromQuery] string? assetType = null,
            [FromQuery] string? subType = null,
            [FromQuery] string? search = null,
            CancellationToken ct = default)
        {
            var q = _db.IsmsAssets.AsNoTracking().Where(a => a.TenantId == _tenant.CurrentTenantId);
            if (!string.IsNullOrWhiteSpace(assetType) && assetType != "ALL")
                q = q.Where(a => a.AssetType == assetType);
            if (!string.IsNullOrWhiteSpace(subType) && subType != "ALL")
                q = q.Where(a => a.SubType == subType);
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(a => EF.Functions.ILike(a.Name, $"%{search}%") || EF.Functions.ILike(a.AssetCode, $"%{search}%"));

            var list = await q.OrderBy(a => a.AssetType).ThenBy(a => a.AssetCode).ToListAsync(ct);
            return Ok(list);
        }

        [HttpPost("sync")]
        [AllowAnonymous]
        public async Task<IActionResult> SyncGraph(CancellationToken ct)
        {
            var (syncedAssets, builtRelations) = await _graph.SyncUnifiedGraphAsync(_tenant.CurrentTenantId, ct);
            return Ok(new { syncedAssets, builtRelations });
        }

        [HttpGet("{idOrCode}/graph")]
        [AllowAnonymous]
        public async Task<IActionResult> GetGraphDetail(string idOrCode, CancellationToken ct)
        {
            var detail = await _graph.GetAssetGraphDetailAsync(_tenant.CurrentTenantId, idOrCode, ct);
            if (detail == null) return NotFound(new { error = "Không tìm thấy tài sản trong đồ thị hợp nhất." });
            return Ok(detail);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Upsert([FromBody] UpsertUnifiedAssetDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(new { error = "Tên tài sản là bắt buộc." });

            var entity = dto.Id.HasValue
                ? await _db.IsmsAssets.FirstOrDefaultAsync(a => a.TenantId == _tenant.CurrentTenantId && a.Id == dto.Id.Value, ct)
                : await _db.IsmsAssets.FirstOrDefaultAsync(a => a.TenantId == _tenant.CurrentTenantId && a.AssetCode == dto.AssetCode, ct);

            if (entity == null)
            {
                entity = new IsmsUnifiedAsset
                {
                    Id = dto.Id ?? Guid.NewGuid(),
                    TenantId = _tenant.CurrentTenantId,
                    AssetCode = string.IsNullOrWhiteSpace(dto.AssetCode) ? $"AST-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}" : dto.AssetCode.Trim(),
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _db.IsmsAssets.Add(entity);
            }

            entity.AssetType = dto.AssetType;
            entity.SubType = dto.SubType;
            entity.OrgTier = dto.OrgTier;
            entity.ParentSystemId = dto.ParentSystemId;
            entity.Name = dto.Name.Trim();
            entity.Classification = dto.Classification;
            entity.Status = dto.Status;
            entity.OwnerUnit = dto.OwnerUnit;
            entity.Custodian = dto.Custodian;
            entity.Location = dto.Location;
            entity.AcquiredDate = dto.AcquiredDate;
            entity.ControlNote = dto.ControlNote;
            entity.AttributesJson = string.IsNullOrWhiteSpace(dto.AttributesJson) ? "{}" : dto.AttributesJson;
            entity.UpdatedAt = DateTimeOffset.UtcNow;

            await _db.SaveChangesAsync(ct);
            return Ok(entity);
        }

        [HttpGet("schemas")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSchemas([FromQuery] string subType = "WORKSTATION_PC", CancellationToken ct = default)
        {
            var fields = await _graph.GetMergedSchemasAsync(_tenant.CurrentTenantId, subType, ct);
            return Ok(fields);
        }

        [HttpPost("schemas")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertSchema([FromBody] UpsertAssetSchemaFieldDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.FieldKey) || string.IsNullOrWhiteSpace(dto.Label))
                return BadRequest(new { error = "Mã trường (FieldKey) và Tên hiển thị (Label) là bắt buộc." });

            var existing = await _db.AssetAttributeSchemas.FirstOrDefaultAsync(
                s => s.TenantId == _tenant.CurrentTenantId && s.SubType == dto.SubType && s.FieldKey == dto.FieldKey, ct);
            if (existing == null)
            {
                existing = new AssetAttributeSchema
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenant.CurrentTenantId,
                    SubType = dto.SubType,
                    FieldKey = dto.FieldKey.Trim()
                };
                _db.AssetAttributeSchemas.Add(existing);
            }

            existing.Label = dto.Label.Trim();
            existing.DataType = dto.DataType;
            existing.OptionsJson = JsonSerializer.Serialize(dto.Options ?? new List<string>());
            existing.ExcelHeader = dto.ExcelHeader;
            existing.ShowInTable = dto.ShowInTable;
            existing.DisplayOrder = dto.DisplayOrder;

            await _db.SaveChangesAsync(ct);
            return Ok(existing);
        }
    }
}
