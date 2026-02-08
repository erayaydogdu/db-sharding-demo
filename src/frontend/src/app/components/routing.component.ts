import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../services/api.service';

@Component({
  selector: 'app-routing',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="routing-page">
      <header class="page-header">
        <h1>🎯 Shard Routing</h1>
        <p>Understand how users are routed to database shards</p>
      </header>

      <div class="grid grid-2">
        <div class="card">
          <h2>🧪 Routing Calculator</h2>
          <p class="description">Enter a User ID to see how it's routed to a shard</p>

          <div class="calc-form">
            <div class="form-group">
              <label>User ID (or generate random)</label>
              <div class="input-group">
                <input [(ngModel)]="userId" placeholder="xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx">
                <button (click)="generateId()" class="btn btn-secondary">🎲</button>
              </div>
            </div>

            <button (click)="calculateRouting()" class="btn btn-primary" style="width: 100%;">Calculate</button>
          </div>

          <div *ngIf="routingResult" class="routing-result">
            <h3>Routing Result</h3>
            <div class="calc-steps">
              <div class="step">
                <span class="step-label">User ID:</span>
                <span class="step-value monospace">{{ routingResult.userId }}</span>
              </div>
              <div class="step">
                <span class="step-label">Hash Code:</span>
                <span class="step-value">{{ routingResult.hashCode }}</span>
              </div>
              <div class="step">
                <span class="step-label">Absolute Hash:</span>
                <span class="step-value">{{ routingResult.absoluteHash }}</span>
              </div>
              <div class="step formula">
                <span class="step-label">Formula:</span>
                <code>|hash| % 3 + 1</code>
              </div>
              <div class="step calc">
                <span class="step-label">Calculation:</span>
                <code>{{ routingResult.absoluteHash }} % 3 + 1 = {{ routingResult.shardId }}</code>
              </div>
            </div>

            <div class="final-result" [class]="'shard-' + routingResult.shardId">
              <span class="label">Target Shard:</span>
              <span class="value">Shard-{{ routingResult.shardId }}</span>
            </div>
          </div>
        </div>

        <div class="card">
          <h2>📐 How It Works</h2>

          <div class="explanation-section">
            <h3>Hash-Based Sharding</h3>
            <p>Each user is assigned to a shard using a deterministic hash function:</p>
            <div class="formula-box">
              <code>shardId = |hash(userId)| % totalShards + 1</code>
            </div>
          </div>

          <div class="explanation-section">
            <h3>Step-by-Step</h3>
            <ol class="steps-list">
              <li>
                <strong>Get User ID</strong>
                <p>A unique identifier for each user</p>
              </li>
              <li>
                <strong>Compute Hash</strong>
                <p>Convert the GUID to a numeric hash code</p>
              </li>
              <li>
                <strong>Absolute Value</strong>
                <p>Ensure positive value with Math.abs()</p>
              </li>
              <li>
                <strong>Modulo</strong>
                <p>hash % 3 gives 0, 1, or 2</p>
              </li>
              <li>
                <strong>Add 1</strong>
                <p>Converts to shard ID (1, 2, or 3)</p>
              </li>
            </ol>
          </div>

          <div class="explanation-section">
            <h3>Why This Works</h3>
            <ul class="benefits-list">
              <li>✅ <strong>Consistent:</strong> Same user always goes to same shard</li>
              <li>✅ <strong>Even Distribution:</strong> ~33% per shard expected</li>
              <li>✅ <strong>No Single Point:</strong> All shards handle equal load</li>
              <li>⚠️ <strong>Rebalancing:</strong> Adding shards requires rehashing</li>
            </ul>
          </div>
        </div>
      </div>

      <div class="card" style="margin-top: 24px;">
        <h2>🔄 Routing Examples</h2>
        <table>
          <thead>
            <tr>
              <th>User ID</th>
              <th>Hash</th>
              <th>|Hash|</th>
              <th>% 3</th>
              <th>Shard</th>
              <th>Visual</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let ex of examples">
              <td class="monospace">{{ ex.id.substring(0, 8) }}...</td>
              <td>{{ ex.hash }}</td>
              <td>{{ ex.absHash }}</td>
              <td>{{ ex.mod }}</td>
              <td><span class="badge" [class]="'shard-badge-' + ex.shard">Shard-{{ ex.shard }}</span></td>
              <td>
                <div class="mini-bar">
                  <div class="segment" *ngFor="let s of [1,2,3]" [class.active]="s === ex.shard" [class]="'seg-' + s"></div>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 32px; }
    .page-header h1 { margin-bottom: 8px; }
    .page-header p { color: #94a3b8; }

    .description { color: #94a3b8; margin-bottom: 20px; font-size: 14px; }

    .calc-form { display: flex; flex-direction: column; gap: 16px; }
    .form-group label { display: block; font-size: 14px; color: #94a3b8; margin-bottom: 8px; }
    .input-group { display: flex; gap: 8px; }
    .input-group input { flex: 1; }

    .routing-result {
      margin-top: 24px;
      padding: 20px;
      background: #0f172a;
      border-radius: 12px;
    }

    .routing-result h3 { margin-bottom: 16px; }

    .calc-steps { display: flex; flex-direction: column; gap: 12px; margin-bottom: 20px; }

    .step { display: flex; gap: 12px; padding: 8px 0; border-bottom: 1px solid #334155; }
    .step:last-child { border-bottom: none; }

    .step-label { color: #94a3b8; min-width: 100px; }
    .step-value { font-weight: 500; }
    .step-value.monospace { font-family: monospace; }

    .step.formula code { background: #334155; padding: 4px 8px; border-radius: 4px; }
    .step.calc code { background: #3b82f6; padding: 4px 8px; border-radius: 4px; color: white; }

    .final-result {
      padding: 20px;
      border-radius: 8px;
      text-align: center;
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .final-result .label { font-size: 14px; color: #94a3b8; }
    .final-result .value { font-size: 32px; font-weight: 700; }

    .final-result.shard-1 { background: #1e3a5f; color: #60a5fa; }
    .final-result.shard-2 { background: #064e3b; color: #34d399; }
    .final-result.shard-3 { background: #78350f; color: #fbbf24; }

    .explanation-section { margin-bottom: 24px; }
    .explanation-section h3 { font-size: 16px; margin-bottom: 12px; color: #e2e8f0; }
    .explanation-section p { font-size: 14px; color: #94a3b8; margin-bottom: 12px; }

    .formula-box {
      background: #0f172a;
      padding: 16px;
      border-radius: 8px;
      text-align: center;
    }
    .formula-box code { font-size: 18px; font-weight: 600; color: #3b82f6; }

    .steps-list { list-style: none; padding: 0; }
    .steps-list li { padding: 12px 0; border-bottom: 1px solid #334155; }
    .steps-list li:last-child { border-bottom: none; }
    .steps-list li strong { display: block; margin-bottom: 4px; }
    .steps-list li p { font-size: 13px; color: #94a3b8; margin: 0; }

    .benefits-list { list-style: none; padding: 0; }
    .benefits-list li { padding: 8px 0; font-size: 14px; }

    .monospace { font-family: monospace; }

    .shard-badge-1 { background: #1e3a5f; color: #60a5fa; }
    .shard-badge-2 { background: #064e3b; color: #34d399; }
    .shard-badge-3 { background: #78350f; color: #fbbf24; }

    .mini-bar { display: flex; gap: 4px; }
    .mini-bar .segment { width: 20px; height: 8px; background: #334155; border-radius: 2px; }
    .mini-bar .segment.active { opacity: 1; }
    .mini-bar .segment:not(.active) { opacity: 0.3; }
    .mini-bar .seg-1 { background: #3b82f6; }
    .mini-bar .seg-2 { background: #10b981; }
    .mini-bar .seg-3 { background: #f59e0b; }
  `]
})
export class RoutingComponent {
  userId = '';
  routingResult: any = null;

  examples = [
    { id: '550e8400-e29b-41d4-a716-446655440000', hash: -123456, absHash: 123456, mod: 0, shard: 1 },
    { id: '6ba7b810-9dad-11d1-80b4-00c04fd430c8', hash: 789012, absHash: 789012, mod: 1, shard: 2 },
    { id: 'f47ac10b-58cc-4372-a567-0e02b2c3d479', hash: -987654, absHash: 987654, mod: 2, shard: 3 },
    { id: 'e0e16150-9d7c-4a21-8766-3d9b0f5c1e2a', hash: 456789, absHash: 456789, mod: 0, shard: 1 },
    { id: 'a1b2c3d4-e5f6-7890-abcd-ef1234567890', hash: -234567, absHash: 234567, mod: 1, shard: 2 }
  ];

  constructor(private api: ApiService) {}

  generateId() {
    this.userId = this.newGuid();
  }

  calculateRouting() {
    if (!this.userId) {
      this.generateId();
    }
    this.routingResult = this.api.calculateRouting(this.userId);
  }

  private newGuid(): string {
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
      const r = Math.random() * 16 | 0;
      const v = c === 'x' ? r : (r & 0x3 | 0x8);
      return v.toString(16);
    });
  }
}
