import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService, Shard } from '../services/api.service';

@Component({
  selector: 'app-shards',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="shards-page">
      <header class="page-header">
        <h1>🔗 Shard Management</h1>
        <p>Monitor and manage your database shards</p>
      </header>

      <div class="actions-bar">
        <button (click)="refresh()" class="btn btn-secondary">🔄 Refresh Status</button>
        <button (click)="initialize()" class="btn btn-primary">⚙️ Initialize Shards</button>
      </div>

      <div *ngIf="loading" class="loading"><div class="spinner"></div></div>

      <div class="shards-grid" *ngIf="!loading">
        <div *ngFor="let shard of shards" class="shard-card" [class.healthy]="shard.isHealthy" [class.unhealthy]="!shard.isHealthy">
          <div class="shard-header">
            <h3>{{ shard.name }}</h3>
            <span class="status-badge" [class.success]="shard.isHealthy" [class.error]="!shard.isHealthy">
              {{ shard.isHealthy ? '✅ Healthy' : '❌ Down' }}
            </span>
          </div>

          <div class="shard-details">
            <div class="detail-row">
              <span class="label">Shard ID:</span>
              <span class="value">{{ shard.shardId }}</span>
            </div>
            <div class="detail-row">
              <span class="label">Connection:</span>
              <span class="value">{{ shard.connectionHost }}:{{ shard.port }}</span>
            </div>
            <div class="detail-row">
              <span class="label">Users:</span>
              <span class="value">{{ shard.userCount | number }}</span>
            </div>
            <div class="detail-row">
              <span class="label">Avg Latency:</span>
              <span class="value">{{ shard.averageLatencyMs | number:'1.0-0' }}ms</span>
            </div>
          </div>

          <div class="shard-viz">
            <div class="data-bar">
              <div class="data-fill" [style.width.%]="getPercent(shard)"></div>
            </div>
            <span class="percent">{{ getPercent(shard) | number:'1.1-1' }}%</span>
          </div>
        </div>
      </div>

      <div class="card" style="margin-top: 24px;">
        <h2>🏗️ Architecture</h2>
        <div class="arch-diagram">
          <div class="arch-level">
            <div class="arch-label">Frontend (Angular)</div>
            <div class="arch-box single">Admin UI</div>
          </div>
          <div class="arch-connector">↓ REST API</div>
          <div class="arch-level">
            <div class="arch-label">Backend (.NET 10)</div>
            <div class="arch-box group">
              <span>Shard Router</span>
              <span>User Service</span>
              <span>Shard Service</span>
            </div>
          </div>
          <div class="arch-connector">↓ Connections</div>
          <div class="arch-level">
            <div class="arch-label">Database Layer</div>
            <div class="arch-boxes">
              <div class="arch-db healthy">Meta (5432)</div>
              <div class="arch-db healthy">Shard 1 (5433)</div>
              <div class="arch-db healthy">Shard 2 (5434)</div>
              <div class="arch-db healthy">Shard 3 (5435)</div>
            </div>
          </div>
        </div>

        <div class="arch-info">
          <h3>Key Components</h3>
          <ul>
            <li><strong>Shard Router:</strong> Hash-based routing using |hash(userId)| % 3 + 1</li>
            <li><strong>Metadata DB:</strong> Stores user-to-shard mappings and shard status</li>
            <li><strong>Cross-Shard Queries:</strong> Parallel queries to all shards, results merged</li>
          </ul>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 24px; }
    .page-header h1 { margin-bottom: 8px; }
    .page-header p { color: #94a3b8; }

    .actions-bar {
      display: flex;
      gap: 12px;
      margin-bottom: 24px;
    }

    .shards-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 24px;
    }

    .shard-card {
      background: #1e293b;
      border-radius: 12px;
      padding: 24px;
      border: 1px solid #334155;
    }

    .shard-card.healthy { border-left: 4px solid #10b981; }
    .shard-card.unhealthy { border-left: 4px solid #ef4444; }

    .shard-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 20px;
    }

    .shard-header h3 { font-size: 18px; }

    .status-badge {
      padding: 4px 12px;
      border-radius: 20px;
      font-size: 12px;
      font-weight: 500;
    }

    .status-badge.success { background: #064e3b; color: #34d399; }
    .status-badge.error { background: #7f1d1d; color: #f87171; }

    .shard-details {
      margin-bottom: 20px;
    }

    .detail-row {
      display: flex;
      justify-content: space-between;
      padding: 8px 0;
      border-bottom: 1px solid #334155;
      font-size: 14px;
    }

    .detail-row .label { color: #94a3b8; }
    .detail-row .value { font-family: monospace; }

    .shard-viz {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .data-bar {
      flex: 1;
      height: 12px;
      background: #334155;
      border-radius: 6px;
      overflow: hidden;
    }

    .data-fill {
      height: 100%;
      background: linear-gradient(90deg, #3b82f6, #10b981);
      transition: width 0.3s;
    }

    .percent { font-size: 14px; font-weight: 500; min-width: 50px; }

    .arch-diagram {
      background: #0f172a;
      border-radius: 12px;
      padding: 32px;
      text-align: center;
    }

    .arch-level { margin-bottom: 16px; }
    .arch-label {
      font-size: 12px;
      color: #94a3b8;
      margin-bottom: 8px;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .arch-box {
      display: inline-block;
      padding: 12px 24px;
      background: #3b82f6;
      border-radius: 8px;
      color: white;
      font-weight: 500;
    }

    .arch-box.group {
      display: flex;
      gap: 12px;
    }

    .arch-box.group span {
      padding: 8px 16px;
      background: rgba(255,255,255,0.2);
      border-radius: 6px;
      font-size: 13px;
    }

    .arch-box.single { background: #6366f1; }

    .arch-connector {
      color: #64748b;
      font-size: 14px;
      margin: 16px 0;
    }

    .arch-boxes {
      display: flex;
      justify-content: center;
      gap: 12px;
    }

    .arch-db {
      padding: 12px 20px;
      border-radius: 8px;
      font-size: 13px;
      font-weight: 500;
    }

    .arch-db.healthy { background: #064e3b; color: #34d399; }
    .arch-db.unhealthy { background: #7f1d1d; color: #f87171; }

    .arch-info {
      margin-top: 32px;
      padding: 24px;
      background: #1e293b;
      border-radius: 12px;
    }

    .arch-info h3 { margin-bottom: 16px; }
    .arch-info ul { list-style: none; }
    .arch-info li {
      padding: 12px 0;
      border-bottom: 1px solid #334155;
      font-size: 14px;
    }
    .arch-info li:last-child { border-bottom: none; }

    @media (max-width: 900px) {
      .shards-grid { grid-template-columns: 1fr; }
      .arch-boxes { flex-wrap: wrap; }
    }
  `]
})
export class ShardsComponent implements OnInit {
  shards: Shard[] = [];
  loading = false;

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loadShards();
  }

  async loadShards() {
    this.loading = true;
    try {
      this.shards = await this.api.getAllShards().toPromise() || [];
    } finally {
      this.loading = false;
    }
  }

  async refresh() {
    await this.api.refreshShards().toPromise();
    await this.loadShards();
  }

  async initialize() {
    await this.api.initializeShards().toPromise();
    await this.loadShards();
  }

  getPercent(shard: Shard): number {
    const total = this.shards.reduce((sum, s) => sum + s.userCount, 0);
    if (total === 0) return 0;
    return (shard.userCount / total) * 100;
  }
}
