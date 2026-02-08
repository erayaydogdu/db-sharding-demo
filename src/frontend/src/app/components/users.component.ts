import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, User, CrossShardResult } from '../services/api.service';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="users-page">
      <header class="page-header">
        <h1>👥 User Management</h1>
        <p>Create and manage users across sharded databases</p>
      </header>

      <div class="grid grid-2">
        <div class="card">
          <h2>&#10133; Create New User</h2>
          <form (ngSubmit)="createUser()" class="user-form">
            <div class="form-group">
              <label>First Name</label>
              <input [(ngModel)]="newUser.firstName" name="firstName" required>
            </div>
            <div class="form-group">
              <label>Last Name</label>
              <input [(ngModel)]="newUser.lastName" name="lastName" required>
            </div>
            <div class="form-group">
              <label>Email</label>
              <input [(ngModel)]="newUser.email" name="email" type="email" required>
            </div>
            <div class="form-group">
              <label>Country</label>
              <input [(ngModel)]="newUser.country" name="country">
            </div>
            <div class="form-group">
              <label>Company</label>
              <input [(ngModel)]="newUser.company" name="company">
            </div>
            <button type="submit" class="btn btn-primary">Create User</button>
          </form>

          <div *ngIf="createdUser" class="created-notice">
            <h4>✅ User Created!</h4>
            <p><strong>User ID:</strong> {{ createdUser.id }}</p>
            <p><strong>Shard:</strong> Shard-{{ createdUser.shardId }}</p>
            <p><strong>Routing:</strong> |hash({{ createdUser.id }})| % 3 + 1 = {{ getShardForUser(createdUser.id) }}</p>
          </div>
        </div>

        <div class="card">
          <h2>🔍 Search Users</h2>
          <div class="search-box">
            <input [(ngModel)]="searchCountry" placeholder="Enter country (e.g., US, UK, DE)">
            <button (click)="searchByCountry()" class="btn btn-secondary">Search</button>
          </div>

          <div *ngIf="searchResults" class="search-results">
            <h4>Found {{ searchResults.totalResults | number }} users in {{ searchCountry }}</h4>
            <p class="timing">Total query time: {{ searchResults.totalQueryTimeMs }}ms</p>
            <div *ngFor="let shardResult of searchResults.results" class="shard-breakdown">
              <h5>{{ shardResult.shardName }}: {{ shardResult.data.length }} users ({{ shardResult.queryTimeMs }}ms)</h5>
            </div>
          </div>
        </div>
      </div>

      <div class="card" style="margin-top: 24px;">
        <div class="card-header">
          <h2>📋 All Users (Cross-Shard Query)</h2>
          <button (click)="loadAllUsers()" class="btn btn-secondary">Refresh</button>
        </div>

        <div *ngIf="loading" class="loading"><div class="spinner"></div></div>

        <div *ngIf="allUsers" class="results-summary">
          <span>{{ allUsers.totalResults | number }} total users</span>
          <span>Query time: {{ allUsers.totalQueryTimeMs }}ms</span>
        </div>

        <table *ngIf="allUsers && !loading">
          <thead>
            <tr>
              <th>Shard</th>
              <th>ID</th>
              <th>Name</th>
              <th>Email</th>
              <th>Country</th>
              <th>Company</th>
              <th>Created</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let user of displayedUsers" [class.shard1]="user.shardId === 1"
                [class.shard2]="user.shardId === 2" [class.shard3]="user.shardId === 3">
              <td><span class="badge" [class]="'shard-badge-' + user.shardId">Shard-{{ user.shardId }}</span></td>
              <td class="id-cell">{{ user.id.substring(0, 8) }}...</td>
              <td>{{ user.firstName }} {{ user.lastName }}</td>
              <td>{{ user.email }}</td>
              <td>{{ user.country || '-' }}</td>
              <td>{{ user.company || '-' }}</td>
              <td>{{ user.createdAt | date:'short' }}</td>
            </tr>
          </tbody>
        </table>

        <div class="pagination" *ngIf="allUsers">
          <button (click)="prevPage()" [disabled]="page === 0" class="btn btn-secondary">Previous</button>
          <span>Page {{ page + 1 }} of {{ totalPages }}</span>
          <button (click)="nextPage()" [disabled]="page >= totalPages - 1" class="btn btn-secondary">Next</button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-header { margin-bottom: 32px; }
    .page-header h1 { margin-bottom: 8px; }
    .page-header p { color: #94a3b8; }

    .user-form { display: flex; flex-direction: column; gap: 16px; }
    .form-group { display: flex; flex-direction: column; gap: 6px; }
    .form-group label { font-size: 14px; color: #94a3b8; }
    .form-group input { padding: 10px; border: 1px solid #475569; border-radius: 6px; background: #0f172a; color: white; }

    .created-notice {
      margin-top: 20px;
      padding: 16px;
      background: #064e3b;
      border-radius: 8px;
    }
    .created-notice h4 { margin-bottom: 8px; color: #34d399; }
    .created-notice p { font-size: 14px; margin: 4px 0; }

    .search-box { display: flex; gap: 12px; }
    .search-box input { flex: 1; }

    .search-results { margin-top: 20px; }
    .search-results h4 { color: #34d399; }
    .timing { font-size: 12px; color: #94a3b8; margin: 8px 0; }

    .shard-breakdown {
      padding: 8px 12px;
      background: #0f172a;
      border-radius: 6px;
      margin: 8px 0;
      font-size: 14px;
    }

    .card-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }

    .results-summary {
      display: flex;
      gap: 24px;
      padding: 12px 16px;
      background: #0f172a;
      border-radius: 8px;
      margin-bottom: 16px;
      font-size: 14px;
      color: #94a3b8;
    }

    .id-cell { font-family: monospace; font-size: 12px; }

    .shard-badge-1 { background: #1e3a5f; color: #60a5fa; }
    .shard-badge-2 { background: #064e3b; color: #34d399; }
    .shard-badge-3 { background: #78350f; color: #fbbf24; }

    tr.shard1 { border-left: 3px solid #3b82f6; }
    tr.shard2 { border-left: 3px solid #10b981; }
    tr.shard3 { border-left: 3px solid #f59e0b; }

    .pagination { display: flex; justify-content: center; align-items: center; gap: 16px; margin-top: 24px; }
  `]
})
export class UsersComponent implements OnInit {
  newUser: Partial<User> = {};
  createdUser: User | null = null;
  searchCountry = '';
  searchResults: CrossShardResult<User> | null = null;
  allUsers: CrossShardResult<User> | null = null;
  displayedUsers: User[] = [];
  loading = false;
  page = 0;
  pageSize = 20;

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loadAllUsers();
  }

  async createUser() {
    try {
      this.createdUser = await this.api.createUser(this.newUser).toPromise() || null;
      this.newUser = {};
      await this.loadAllUsers();
    } catch (err) {
      console.error('Failed to create user', err);
    }
  }

  async searchByCountry() {
    if (!this.searchCountry) return;
    try {
      this.searchResults = await this.api.searchByCountry(this.searchCountry).toPromise() || null;
    } catch (err) {
      console.error('Search failed', err);
    }
  }

  async loadAllUsers() {
    this.loading = true;
    try {
      this.allUsers = await this.api.getAllUsers().toPromise() || null;
      this.updateDisplayedUsers();
    } finally {
      this.loading = false;
    }
  }

  updateDisplayedUsers() {
    if (!this.allUsers) return;
    const all = this.allUsers.results.flatMap(r => r.data);
    const start = this.page * this.pageSize;
    this.displayedUsers = all.slice(start, start + this.pageSize);
  }

  get totalPages(): number {
    if (!this.allUsers) return 0;
    return Math.ceil(this.allUsers.totalResults / this.pageSize);
  }

  prevPage() {
    if (this.page > 0) { this.page--; this.updateDisplayedUsers(); }
  }

  nextPage() {
    if (this.page < this.totalPages - 1) { this.page++; this.updateDisplayedUsers(); }
  }

  getShardForUser(userId: string): number {
    const guid = userId.replace(/-/g, '');
    let hash = 0;
    for (let i = 0; i < guid.length; i++) {
      const char = guid.charCodeAt(i);
      hash = ((hash << 5) - hash) + char;
      hash = hash & hash;
    }
    return (Math.abs(hash) % 3) + 1;
  }
}
