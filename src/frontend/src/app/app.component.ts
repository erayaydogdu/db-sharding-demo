import { Component } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="app-container">
      <nav class="sidebar">
        <div class="nav-header">
          <h1>🗄️ Sharding Demo</h1>
          <p>.NET 10 + PostgreSQL</p>
        </div>
        <ul class="nav-links">
          <li><a routerLink="/dashboard" routerLinkActive="active">📊 Dashboard</a></li>
          <li><a routerLink="/users" routerLinkActive="active">👥 Users</a></li>
          <li><a routerLink="/shards" routerLinkActive="active">🔗 Shards</a></li>
          <li><a routerLink="/routing" routerLinkActive="active">🎯 Routing</a></li>
        </ul>
        <div class="nav-footer">
          <a href="http://localhost:5000/swagger" target="_blank">📚 Swagger API</a>
        </div>
      </nav>
      <main class="main-content">
        <router-outlet></router-outlet>
      </main>
    </div>
  `,
  styles: [`
    .app-container {
      display: flex;
      min-height: 100vh;
    }

    .sidebar {
      width: 260px;
      background: #1e293b;
      border-right: 1px solid #334155;
      padding: 24px;
      display: flex;
      flex-direction: column;
    }

    .nav-header {
      margin-bottom: 32px;
    }

    .nav-header h1 {
      font-size: 20px;
      margin-bottom: 4px;
    }

    .nav-header p {
      color: #94a3b8;
      font-size: 12px;
    }

    .nav-links {
      list-style: none;
      flex: 1;
    }

    .nav-links li {
      margin-bottom: 8px;
    }

    .nav-links a {
      display: block;
      padding: 12px 16px;
      border-radius: 8px;
      color: #94a3b8;
      text-decoration: none;
      transition: all 0.2s;
    }

    .nav-links a:hover {
      background: #334155;
      color: #e2e8f0;
    }

    .nav-links a.active {
      background: #3b82f6;
      color: white;
    }

    .nav-footer {
      padding-top: 24px;
      border-top: 1px solid #334155;
    }

    .nav-footer a {
      color: #3b82f6;
      text-decoration: none;
      font-size: 14px;
    }

    .main-content {
      flex: 1;
      padding: 32px;
      overflow-y: auto;
    }
  `]
})
export class AppComponent {}
