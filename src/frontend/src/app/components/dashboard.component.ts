import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService, Shard, User } from '../services/api.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="dashboard">
      <header class="page-header">
        <h1>📊 Dashboard</h1>
        <p>Overview of your sharded database system</p>
      </header>

      <div class="stats-grid" *ngIf="shards.length > 0">
        <div class="stat-card">
          <div class="stat-icon">🗄️</div>
          <div class="stat-content">
            <span class="stat-value">{{ shards.length }}</span>
            <span class="stat-label">Total Shards</span>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon">👥</div>
          <div class="stat-content">
            <span class="stat-value">{{ totalUsers | number }}</span>
            <span class="stat-label">Total Users</span>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon">✅</div>
          <div class="stat-content">
            <span class="stat-value">{{ healthyShards }}</span>
            <span class="stat-label">Healthy Shards</span>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon">⚡</div>
          <div class="stat-content">
            <span class="stat-value">{{ avgLatency | number:'1.0-0' }}ms</span>
            <span class="stat-label">Avg Latency</span>
          </div>
        </div>
      </div>

      <div class="grid grid-2">
        <div class="card">
          <h2>🔗 Shard Status</h2>
          <div *ngIf="loading" class="loading"><div class="spinner"></div></div>
          <table *ngIf="!loading">
            <thead>
              <tr>
                <th>Shard</th>
                <th>Users</th>
                <th>Distribution</th>
                <th>Health</th>
                <th>Latency</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let shard of shards">
                <td>{{ shard.name }}</td>
                <td>{{ shard.userCount | number }}</td>
                <td>
                  <div class="progress-bar">
                    <div class="progress-fill" [style.width.%]="getDistribution(shard)"></div>
                  </div>
                  <span class="percent">{{ getDistribution(shard) | number:'1.1-1' }}%</span>
                </td>
                <td>
                  <span class="badge" [class.badge-success]="shard.isHealthy" [class.badge-error]="!shard.isHealthy">
                    {{ shard.isHealthy ? 'Healthy' : 'Down' }}
                  </span>
                </td>
                <td>{{ shard.averageLatencyMs | number:'1.0-0' }}ms</td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="card">
          <h2>📈 Data Distribution</h2>
          <div class="distribution-viz">
            <div class="dist-bar">
              <div class="dist-segment shard1" *ngFor="let shard of shards.slice(0,1)"
                   [style.width.%]="getDistribution(shards[0])">
                <span>Shard 1</span>
                <span>{{ shards[0]?.userCount | number }}</span>
              </div>
              <div class="dist-segment shard2" *ngFor="let shard of shards.slice(1,2)"
                   [style.width.%]="getDistribution(shards[1])">
                <span>Shard 2</span>
                <span>{{ shards[1]?.userCount | number }}</span>
              </div>
              <div class="dist-segment shard3" *ngFor="let shard of shards.slice(2,3)"
                   [style.width.%]="getDistribution(shards[2])">
                <span>Shard 3</span>
                <span>{{ shards[2]?.userCount | number }}</span>
              </div>
            </div>
            <p class="note">Hash-based distribution should be ~33% per shard</p>
          </div>

          <h3 style="margin-top: 24px;">🧮 How Hash Sharding Works</h3>
          <div class="explanation">
            <code>shardId = |hash(userId)| % 3 + 1</code>
            <ul>
              <li><strong>User ID</strong> → Unique identifier for each user</li>
              <li><strong>Hash Function</strong> → Converts ID to a number</li>
              <li><strong>Modulo (%)</strong> → Distributes users evenly (0, 1, or 2)</li>
              <li><strong>+ 1</strong> → Converts to shard ID (1, 2, or 3)</li>
            </ul>
          </div>
        </div>
      </div>

      <div class="card" style="margin-top: 24px;">
        <h2>👥 Sample Users from Each Shard</h2>
        <div *ngIf="loading" class="loading"><div class="spinner"></div></div>
        <div class="grid grid-3" *ngIf="!loading">
          <div *ngFor="let shardUsers of sampleUsers">
            <h4>Shard {{ shardUsers.shardId }}</h4>
            <div class="mini-user" *ngFor="let user of shardUsers.users.slice(0, 3)">
              <span class="name">{{ user.firstName }} {{ user.lastName }}</span>
              <span class="email">{{ user.email }}</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-header {
      margin-bottom: 32px;
    }
    .page-header h1 { margin-bottom: 8px; }
    .page-header p { color: #94a3b8; }

    .stats-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 24px;
      margin-bottom: 24px;
    }

    .stat-card {
      background: #1e293b;
      border-radius: 12px;
      padding: 24px;
      display: flex;
      align-items: center;
      gap: 16px;
      border: 1px solid #334155;
    }

    .stat-icon {
      font-size: 32px;
    }

    .stat-content {
      display: flex;
      flex-direction: column;
    }

    .stat-value {
      font-size: 28px;
      font-weight: 700;
      color: #f8fafc;
    }

    .stat-label {
      color: #94a3b8;
      font-size: 14px;
    }

    .progress-bar {
      width: 100px;
      height: 8px;
      background: #334155;
      border-radius: 4px;
      overflow: hidden;
      display: inline-block;
      vertical-align: middle;
      margin-right: 8px;
    }

    .progress-fill {
      height: 100%;
      background: #3b82f6;
      transition: width 0.3s;
    }

    .percent {
      font-size: 12px;
      color: #94a3b8;
    }

    .distribution-viz {
      padding: 20px 0;
    }

    .dist-bar {
      display: flex;
      height: 60px;
      border-radius: 8px;
      overflow: hidden;
    }

    .dist-segment {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      color: white;
      font-weight: 500;
      transition: width 0.3s;
    }

    .dist-segment span:first-child {
      font-size: 12px;
      opacity: 0.9;
    }

    .dist-segment span:last-child {
      font-size: 16px;
      font-weight: 700;
    }

    .shard1 { background: #3b82f6; }
    .shard2 { background: #10b981; }
    .shard3 { background: #f59e0b; }

    .note {
      text-align: center;
      color: #94a3b8;
      font-size: 12px;
      margin-top: 12px;
    }

    .explanation {
      background: #0f172a;
      border-radius: 8px;
      padding: 16px;
      margin-top: 16px;
    }

    .explanation code {
      display: block;
      background: #334155;
      padding: 12px;
      border-radius: 6px;
      font-size: 14px;
      margin-bottom: 16px;
    }

    .explanation ul {
      list-style: none;
      padding: 0;
    }

    .explanation li {
      padding: 8px 0;
      border-bottom: 1px solid #1e293b;
      font-size: 14px;
      color: #cbd5e1;
    }

    .explanation li:last-child {
      border-bottom: none;
    }

    .mini-user {
      padding: 8px 0;
      border-bottom: 1px solid #334155;
      font-size: 13px;
    }

    .mini-user .name {
      display: block;
      color: #f8fafc;
    }

    .mini-user .email {
      font-size: 11px;
      color: #94a3b8;
    }

    @media (max-width: 1024px) {
      .stats-grid { grid-template-columns: repeat(2, 1fr); }
    }
  `]
})
export class DashboardComponent implements OnInit {
  shards: Shard[] = [];
  sampleUsers: { shardId: number; users: User[] }[] = [];
  loading = true;

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loadData();
  }

  async loadData() {
    this.loading = true;
    try {
      this.shards = await this.api.getAllShards().toPromise() || [];

      const dist = await this.api.getShardDistribution().toPromise() || {};

      this.sampleUsers = [];
      for (let i = 1; i <= 3; i++) {
        const users = await this.api.getShardUsers(i).toPromise() || [];
        this.sampleUsers.push({ shardId: i, users });
      }
    } finally {
      this.loading = false;
    }
  }

  get totalUsers(): number {
    return this.shards.reduce((sum, s) => sum + s.userCount, 0);
  }

  get healthyShards(): number {
    return this.shards.filter(s => s.isHealthy).length;
  }

  get avgLatency(): number {
    if (this.shards.length === 0) return 0;
    return this.shards.reduce((sum, s) => sum + s.averageLatencyMs, 0) / this.shards.length;
  }

  getDistribution(shard: Shard): number {
    if (this.totalUsers === 0) return 0;
    return (shard.userCount / this.totalUsers) * 100;
  }
}
