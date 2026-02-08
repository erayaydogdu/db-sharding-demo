import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  country?: string;
  company?: string;
  shardId: number;
  createdAt: string;
  updatedAt?: string;
}

export interface Shard {
  shardId: number;
  name: string;
  userCount: number;
  isHealthy: boolean;
  averageLatencyMs: number;
  connectionHost: string;
  port: number;
}

export interface CrossShardResult<T> {
  totalResults: number;
  totalQueryTimeMs: number;
  latencyPerShard: { [key: number]: number };
  results: ShardResult<T>[];
}

export interface ShardResult<T> {
  shardId: number;
  shardName: string;
  queryTimeMs: number;
  data: T[];
}

export interface RoutingInfo {
  userId: string;
  hashCode: number;
  absoluteHash: number;
  totalShards: number;
  shardIndex: number;
  shardId: number;
  formula: string;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private baseUrl = '/api';

  constructor(private http: HttpClient) {}

  getAllShards(): Observable<Shard[]> {
    return this.http.get<Shard[]>(`${this.baseUrl}/shards`);
  }

  getShard(shardId: number): Observable<Shard> {
    return this.http.get<Shard>(`${this.baseUrl}/shards/${shardId}`);
  }

  getShardDistribution(): Observable<{ [key: number]: number }> {
    return this.http.get<{ [key: number]: number }>(`${this.baseUrl}/shards/distribution`);
  }

  refreshShards(): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/shards/refresh`, {});
  }

  initializeShards(): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/shards/initialize`, {});
  }

  getShardUsers(shardId: number): Observable<User[]> {
    return this.http.get<User[]>(`${this.baseUrl}/shards/${shardId}/users`);
  }

  getAllUsers(): Observable<CrossShardResult<User>> {
    return this.http.get<CrossShardResult<User>>(`${this.baseUrl}/users`);
  }

  getUser(id: string): Observable<User> {
    return this.http.get<User>(`${this.baseUrl}/users/${id}`);
  }

  createUser(user: Partial<User>): Observable<User> {
    return this.http.post<User>(`${this.baseUrl}/users`, user);
  }

  updateUser(id: string, user: Partial<User>): Observable<User> {
    return this.http.put<User>(`${this.baseUrl}/users/${id}`, user);
  }

  deleteUser(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/users/${id}`);
  }

  searchByCountry(country: string): Observable<CrossShardResult<User>> {
    return this.http.get<CrossShardResult<User>>(`${this.baseUrl}/users/search/country/${country}`);
  }

  getRoutingInfo(id: string): Observable<RoutingInfo> {
    return this.http.get<RoutingInfo>(`${this.baseUrl}/users/${id}/routing`);
  }

  calculateRouting(userId: string): RoutingInfo {
    const guid = userId ? new Guid(userId) : new Guid();
    const hash = Math.abs(this.simpleHash(guid.toString()));
    const totalShards = 3;
    const shardIndex = hash % totalShards;
    const shardId = shardIndex + 1;

    return {
      userId: guid.toString(),
      hashCode: this.simpleHash(guid.toString()),
      absoluteHash: hash,
      totalShards,
      shardIndex,
      shardId,
      formula: `shardId = |${this.simpleHash(guid.toString())}| % ${totalShards} + 1 = ${hash} % ${totalShards} + 1 = ${shardId}`
    };
  }

  private simpleHash(str: string): number {
    let hash = 0;
    for (let i = 0; i < str.length; i++) {
      const char = str.charCodeAt(i);
      hash = ((hash << 5) - hash) + char;
      hash = hash & hash;
    }
    return hash;
  }
}

class Guid {
  private value: string;

  constructor(guid?: string) {
    if (guid) {
      this.value = guid;
    } else {
      this.value = this.generate();
    }
  }

  private generate(): string {
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
      const r = Math.random() * 16 | 0;
      const v = c === 'x' ? r : (r & 0x3 | 0x8);
      return v.toString(16);
    });
  }

  toString(): string {
    return this.value;
  }
}
