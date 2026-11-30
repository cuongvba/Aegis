import { useEffect, useState } from 'react';
import api from '@/services/api';

export interface SystemCapabilitiesSnapshot {
  worldProfile: 'SOVEREIGN_VAULT' | 'NANO_LITE';
  impactMode: string;
  isNanoLite: boolean;
  strictJwtAuth: boolean;
  enableBackgroundWorkers: boolean;
  enableEnterpriseBilling: boolean;
  enableKeycloak: boolean;
  enableOfflineSync: boolean;
  recommendedMemoryBudgetMb: number;
  enabledModules: string[];
}

const DEFAULT_CAPABILITIES: SystemCapabilitiesSnapshot = {
  worldProfile: 'SOVEREIGN_VAULT',
  impactMode: 'sovereign',
  isNanoLite: false,
  strictJwtAuth: false,
  enableBackgroundWorkers: true,
  enableEnterpriseBilling: true,
  enableKeycloak: true,
  enableOfflineSync: true,
  recommendedMemoryBudgetMb: 8192,
  enabledModules: ['PRACTICE', 'QUIZ', 'ARENA', 'VISUAL_LAB', 'OFFICE_STUDIO', 'KIDS_WORLD', 'OFFLINE_SYNC', 'AI_SYMPOSIUM', 'ISMS', 'OMNIWORK', 'BILLING', 'KEYCLOAK_OIDC'],
};

let cachedSnapshot: SystemCapabilitiesSnapshot | null = null;

export function useSystemCapabilities(): SystemCapabilitiesSnapshot {
  const [caps, setCaps] = useState<SystemCapabilitiesSnapshot>(cachedSnapshot ?? DEFAULT_CAPABILITIES);

  useEffect(() => {
    if (cachedSnapshot) return;
    let active = true;
    api.get<SystemCapabilitiesSnapshot>('/system/capabilities')
      .then((res: { data: SystemCapabilitiesSnapshot }) => {
        if (res.data && res.data.worldProfile) {
          cachedSnapshot = res.data;
          if (active) setCaps(res.data);
        }
      })
      .catch(() => { /* fallback to default */ });
    return () => { active = false; };
  }, []);

  return caps;
}
